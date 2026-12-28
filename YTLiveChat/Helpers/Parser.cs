using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using YTLiveChat.Contracts.Models; // Use the contract namespace
using YTLiveChat.Models; // Internal models namespace
using YTLiveChat.Models.Response; // Internal response models namespace
using Action = YTLiveChat.Models.Response.Action; // Explicitly use internal Action

namespace YTLiveChat.Helpers;

internal static partial class Parser
{
    public static FetchOptions GetOptionsFromLivePage(string raw)
    {
        string liveId = TryExtractLiveId(raw) ?? throw new Exception("Live Stream ID not found");
        Match replayResult = ReplayRegex().Match(raw);
        if (replayResult.Success)
        {
            throw new Exception($"{liveId} is finished live (isReplay: true found)");
        }

        Match keyResult = ApiKeyRegex().Match(raw);
        string apiKey = keyResult.Success
            ? keyResult.Groups[1].Value
            : throw new Exception("API Key (INNERTUBE_API_KEY) not found");
        Match verResult = ClientVersionRegex().Match(raw);
        string clientVersion = verResult.Success
            ? verResult.Groups[1].Value
            : throw new Exception("Client Version (INNERTUBE_CONTEXT_CLIENT_VERSION) not found");
        Match continuationResult = ContinuationRegex().Match(raw);
        string continuation = continuationResult.Success
            ? continuationResult.Groups[1].Value
            : throw new Exception("Initial Continuation token not found");
        return new()
        {
            ApiKey = apiKey,
            ClientVersion = clientVersion,
            Continuation = continuation,
            LiveId = liveId,
            ChannelId = TryExtractOwnerChannelId(raw),
        };
    }

    // The player's details name the stream's channel; a page without them (see TryExtractLiveId) still links the
    // channel below the video.
    private static string? TryExtractOwnerChannelId(string raw)
    {
        Match match = ExternalChannelIdRegex().Match(raw);
        if (!match.Success)
        {
            match = VideoOwnerRegex().Match(raw);
        }

        return match.Success ? match.Groups[1].Value : null;
    }

    // The canonical link names the page's video. On a page served behind YouTube's sign-in check ("Sign in to confirm
    // you're not a bot", what datacenter addresses get for a live stream) it reads "undefined" and the player response
    // is a bare refusal, but ytInitialData, which carries the chat, still names the video it was rendered for (#87).
    private static string? TryExtractLiveId(string raw)
    {
        Match canonicalLinkResult = LiveIdRegex().Match(raw);
        if (canonicalLinkResult.Success)
        {
            return canonicalLinkResult.Groups[1].Value;
        }

        string? json = ExtractJsonObjectAfterMarker(raw, "ytInitialData");
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        using JsonDocument document = JsonDocument.Parse(json!);
        return
            document.RootElement.TryGetProperty("currentVideoEndpoint", out JsonElement endpoint)
            && endpoint.TryGetProperty("watchEndpoint", out JsonElement watch)
            && ReadString(watch, "videoId") is { Length: 11 } videoId
            ? videoId
            : null;
    }

    /// <summary>
    /// Best-effort check to determine whether the fetched watch page represents an actively broadcasting livestream.
    /// Returns false for replay/upcoming pages and when no clear live-state marker can be found.
    /// </summary>
    public static bool IsActivelyBroadcastingLivePage(string raw)
    {
        if (ReplayRegex().IsMatch(raw))
        {
            return false;
        }

        Match upcomingResult = IsUpcomingRegex().Match(raw);
        if (
            upcomingResult.Success
            && upcomingResult.Groups[1].Value.Equals("true", StringComparison.OrdinalIgnoreCase)
        )
        {
            return false;
        }

        Match isLiveNowResult = IsLiveNowRegex().Match(raw);
        if (isLiveNowResult.Success)
        {
            return isLiveNowResult
                .Groups[1]
                .Value.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        Match isLiveResult = IsLiveRegex().Match(raw);
        return isLiveResult.Success
            && isLiveResult.Groups[1].Value.Equals("true", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Whether an innertube <c>player</c> response shows the stream broadcasting. Observed 2026-11-17: a live
    /// stream has <c>liveBroadcastDetails.isLiveNow</c> true (and <c>videoDetails.isLive</c>); a waiting room has
    /// it false with <c>videoDetails.isUpcoming</c> and an offline slate; an ended one false with an
    /// <c>endTimestamp</c>.
    /// </summary>
    public static bool IsBroadcastingPlayerResponse(string json)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            if (
                root.TryGetProperty("microformat", out JsonElement microformat)
                && microformat.TryGetProperty("playerMicroformatRenderer", out JsonElement renderer)
                && renderer.TryGetProperty("liveBroadcastDetails", out JsonElement details)
                && details.TryGetProperty("isLiveNow", out JsonElement isLiveNow)
                && isLiveNow.ValueKind is JsonValueKind.True or JsonValueKind.False
            )
            {
                return isLiveNow.ValueKind == JsonValueKind.True;
            }

            return root.TryGetProperty("videoDetails", out JsonElement video)
                && video.TryGetProperty("isLive", out JsonElement isLive)
                && isLive.ValueKind == JsonValueKind.True
                && !(
                    video.TryGetProperty("isUpcoming", out JsonElement isUpcoming)
                    && isUpcoming.ValueKind == JsonValueKind.True
                );
        }
        catch (JsonException)
        {
            // An unreadable response says nothing about the stream; the next check asks again.
            return false;
        }
    }

    /// <summary>
    /// Whether an innertube <c>player</c> response is YouTube's sign-in check, which says nothing about the stream.
    /// Datacenter addresses get it for live and past streams, while a waiting room is answered in full.
    /// </summary>
    public static bool IsSignInCheckPlayerResponse(string json)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            return root.TryGetProperty("playabilityStatus", out JsonElement playability)
                && ReadString(playability, "status") == "LOGIN_REQUIRED"
                && !root.TryGetProperty("videoDetails", out _);
        }
        catch (JsonException)
        {
            // An unreadable response says nothing about the stream; the next check asks again.
            return false;
        }
    }

    /// <summary>
    /// Whether stream metadata shows the stream broadcasting. The viewership counts a waiting room as live too, so
    /// the date text decides: "Started streaming ..." while live, "Scheduled for ..." before and "Streamed live ..."
    /// after.
    /// </summary>
    public static bool IsBroadcastingMetadata(Contracts.Models.StreamMetadataItem metadata) =>
        metadata.IsLive == true
        && metadata.DateText?.StartsWith("Started streaming", StringComparison.Ordinal) == true;

    /// <summary>
    /// Extracts stream candidates from a channel streams page.
    /// </summary>
    public static IReadOnlyList<StreamPageCandidate> ExtractStreamCandidatesFromStreamsPage(
        string raw
    )
    {
        // Prefer structured JSON traversal when available; regex extraction remains as fallback.
        IReadOnlyList<StreamPageCandidate> jsonCandidates =
            ExtractStreamCandidatesFromStreamsPageJson(raw);
        if (jsonCandidates.Count > 0)
        {
            return jsonCandidates;
        }

        Dictionary<string, StreamPageCandidate> byId = new(StringComparer.Ordinal);
        List<string> order = [];

        MatchCollection idMatches = StreamsVideoIdRegex().Matches(raw);
        for (int i = 0; i < idMatches.Count; i++)
        {
            Match idMatch = idMatches[i];
            if (!idMatch.Success)
            {
                continue;
            }

            string liveId = idMatch.Groups[1].Value;
            int start = idMatch.Index;
            int end = i + 1 < idMatches.Count ? idMatches[i + 1].Index : raw.Length;
            int windowLength = end - start;
            if (windowLength <= 0 || end > raw.Length)
            {
                continue;
            }

            string window = raw.Substring(start, windowLength);
            string? overlayStyle = TryGetGroupValue(StreamsOverlayStyleRegex().Match(window), 1);
            string? viewCountText = TryExtractViewCountText(window);
            long? upcomingStartTime = null;
            string? startRaw = TryGetGroupValue(StreamsUpcomingStartTimeRegex().Match(window), 1);
            if (long.TryParse(startRaw, out long parsedStart))
            {
                upcomingStartTime = parsedStart;
            }

            string viewCount = viewCountText ?? string.Empty;
            bool isLive =
                string.Equals(overlayStyle, "LIVE", StringComparison.OrdinalIgnoreCase)
                || viewCount.IndexOf("watching", StringComparison.OrdinalIgnoreCase) >= 0;

            bool isUpcoming =
                string.Equals(overlayStyle, "UPCOMING", StringComparison.OrdinalIgnoreCase)
                || upcomingStartTime.HasValue
                || viewCount.IndexOf("waiting", StringComparison.OrdinalIgnoreCase) >= 0;

            StreamPageCandidate candidate = new(
                liveId,
                isLive,
                isUpcoming,
                upcomingStartTime,
                viewCountText,
                null,
                null,
                null,
                null
            );

            if (!byId.ContainsKey(liveId))
            {
                byId[liveId] = candidate;
                order.Add(liveId);
                continue;
            }

            StreamPageCandidate existing = byId[liveId];
            byId[liveId] = new(
                existing.LiveId,
                existing.IsLive || candidate.IsLive,
                existing.IsUpcoming || candidate.IsUpcoming,
                MergeUpcomingStartTime(existing.UpcomingStartTime, candidate.UpcomingStartTime),
                existing.ViewCountText ?? candidate.ViewCountText,
                existing.Title ?? candidate.Title,
                existing.ThumbnailUrl ?? candidate.ThumbnailUrl,
                existing.PublishedTimeText ?? candidate.PublishedTimeText,
                existing.LengthText ?? candidate.LengthText
            );
        }

        List<StreamPageCandidate> result = new(order.Count);
        foreach (string id in order)
        {
            result.Add(byId[id]);
        }

        return result;
    }

    private static IReadOnlyList<StreamPageCandidate> ExtractStreamCandidatesFromStreamsPageJson(
        string raw
    )
    {
        string? json = ExtractJsonObjectAfterMarker(raw, "ytInitialData");
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            using JsonDocument doc = JsonDocument.Parse(json!);
            Dictionary<string, StreamPageCandidate> byId = new(StringComparer.Ordinal);
            List<string> order = [];

            CollectVideoRenderers(doc.RootElement, byId, order);

            List<StreamPageCandidate> result = new(order.Count);
            foreach (string id in order)
            {
                result.Add(byId[id]);
            }

            return result;
        }
        catch
        {
            return [];
        }
    }

    private static void CollectVideoRenderers(
        JsonElement element,
        Dictionary<string, StreamPageCandidate> byId,
        List<string> order
    )
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (JsonProperty property in element.EnumerateObject())
                {
                    if (property.NameEquals("videoRenderer"))
                    {
                        AddStreamCandidateFromVideoRenderer(property.Value, byId, order);
                    }
                    else if (property.NameEquals("lockupViewModel"))
                    {
                        AddStreamCandidateFromLockup(property.Value, byId, order);
                    }

                    CollectVideoRenderers(property.Value, byId, order);
                }
                break;
            case JsonValueKind.Array:
                foreach (JsonElement item in element.EnumerateArray())
                {
                    CollectVideoRenderers(item, byId, order);
                }
                break;
        }
    }

    private static void AddStreamCandidateFromVideoRenderer(
        JsonElement videoRenderer,
        Dictionary<string, StreamPageCandidate> byId,
        List<string> order
    )
    {
        if (
            !videoRenderer.TryGetProperty("videoId", out JsonElement videoIdElement)
            || videoIdElement.ValueKind != JsonValueKind.String
        )
        {
            return;
        }

        string? liveId = videoIdElement.GetString();
        if (string.IsNullOrWhiteSpace(liveId))
        {
            return;
        }
        string liveIdNonNull = liveId!;

        string? overlayStyle = ExtractOverlayStyle(videoRenderer);
        string? viewCountText = ExtractViewCountText(videoRenderer);
        long? upcomingStartTime = ExtractUpcomingStartTime(videoRenderer);

        bool isLive =
            string.Equals(overlayStyle, "LIVE", StringComparison.OrdinalIgnoreCase)
            || (viewCountText?.IndexOf("watching", StringComparison.OrdinalIgnoreCase) >= 0);
        bool isUpcoming =
            string.Equals(overlayStyle, "UPCOMING", StringComparison.OrdinalIgnoreCase)
            || upcomingStartTime.HasValue
            || (viewCountText?.IndexOf("waiting", StringComparison.OrdinalIgnoreCase) >= 0);

        // Extract title
        string? title = null;
        if (videoRenderer.TryGetProperty("title", out JsonElement titleEl))
            TryReadTextFromRunsOrSimple(titleEl, out title);

        // Extract best thumbnail (last entry = highest resolution)
        string? thumbnailUrl = null;
        if (
            videoRenderer.TryGetProperty("thumbnail", out JsonElement thumbContainer)
            && thumbContainer.TryGetProperty("thumbnails", out JsonElement thumbs)
            && thumbs.ValueKind == JsonValueKind.Array
            && thumbs.GetArrayLength() > 0
        )
        {
            JsonElement lastThumb = thumbs[thumbs.GetArrayLength() - 1];
            if (lastThumb.TryGetProperty("url", out JsonElement urlEl))
                thumbnailUrl = urlEl.GetString();
        }

        // publishedTimeText (Past streams)
        string? publishedTimeText = null;
        if (videoRenderer.TryGetProperty("publishedTimeText", out JsonElement pubTimeEl))
            TryReadTextFromRunsOrSimple(pubTimeEl, out publishedTimeText);

        // lengthText (Past streams — duration like "1:23:45")
        string? lengthText = null;
        if (videoRenderer.TryGetProperty("lengthText", out JsonElement lenEl))
            TryReadTextFromRunsOrSimple(lenEl, out lengthText);

        StreamPageCandidate candidate = new(
            liveIdNonNull,
            isLive,
            isUpcoming,
            upcomingStartTime,
            viewCountText,
            title,
            thumbnailUrl,
            publishedTimeText,
            lengthText
        );

        if (!byId.ContainsKey(liveIdNonNull))
        {
            byId[liveIdNonNull] = candidate;
            order.Add(liveIdNonNull);
            return;
        }

        StreamPageCandidate existing = byId[liveIdNonNull];
        byId[liveIdNonNull] = new(
            existing.LiveId,
            existing.IsLive || candidate.IsLive,
            existing.IsUpcoming || candidate.IsUpcoming,
            MergeUpcomingStartTime(existing.UpcomingStartTime, candidate.UpcomingStartTime),
            existing.ViewCountText ?? candidate.ViewCountText,
            existing.Title ?? candidate.Title,
            existing.ThumbnailUrl ?? candidate.ThumbnailUrl,
            existing.PublishedTimeText ?? candidate.PublishedTimeText,
            existing.LengthText ?? candidate.LengthText
        );
    }

    // The streams tab as YouTube serves it since 2026: one lockupViewModel per entry. The state is read from
    // markers that do not depend on language: a live entry carries the LIVE badge style, a past one a duration as
    // its badge text, and an upcoming one any other badge text ("Upcoming", "Anstehend", ...). An upcoming entry
    // gives its start only as text, which the page is requested in English and UTC for
    // ("Scheduled for 12/22/26, 1:00 AM"); in any other form the start is left out.
    private static void AddStreamCandidateFromLockup(
        JsonElement lockup,
        Dictionary<string, StreamPageCandidate> byId,
        List<string> order
    )
    {
        if (
            !lockup.TryGetProperty("contentId", out JsonElement idElement)
            || idElement.ValueKind != JsonValueKind.String
            || (
                lockup.TryGetProperty("contentType", out JsonElement typeElement)
                && typeElement.GetString() != "LOCKUP_CONTENT_TYPE_VIDEO"
            )
        )
        {
            return;
        }

        string? liveId = idElement.GetString();
        if (string.IsNullOrWhiteSpace(liveId) || byId.ContainsKey(liveId!))
        {
            return;
        }

        string? badgeText = null;
        string? badgeStyle = null;
        string? thumbnailUrl = null;
        if (
            lockup.TryGetProperty("contentImage", out JsonElement image)
            && image.TryGetProperty("thumbnailViewModel", out JsonElement thumbnail)
        )
        {
            if (
                thumbnail.TryGetProperty("image", out JsonElement thumbnailImage)
                && thumbnailImage.TryGetProperty("sources", out JsonElement sources)
                && sources.ValueKind == JsonValueKind.Array
                && sources.GetArrayLength() > 0
                && sources[sources.GetArrayLength() - 1].TryGetProperty("url", out JsonElement url)
            )
            {
                thumbnailUrl = url.GetString();
            }

            if (
                thumbnail.TryGetProperty("overlays", out JsonElement overlays)
                && overlays.ValueKind == JsonValueKind.Array
            )
            {
                foreach (JsonElement overlay in overlays.EnumerateArray())
                {
                    if (
                        overlay.TryGetProperty(
                            "thumbnailBottomOverlayViewModel",
                            out JsonElement bottom
                        )
                        && bottom.TryGetProperty("badges", out JsonElement badges)
                        && badges.ValueKind == JsonValueKind.Array
                        && badges.GetArrayLength() > 0
                        && badges[0]
                            .TryGetProperty("thumbnailBadgeViewModel", out JsonElement badge)
                    )
                    {
                        badgeText = badge.TryGetProperty("text", out JsonElement t)
                            ? t.GetString()
                            : null;
                        badgeStyle = badge.TryGetProperty("badgeStyle", out JsonElement st)
                            ? st.GetString()
                            : null;
                        break;
                    }
                }
            }
        }

        string? title = null;
        List<string> metadata = [];
        if (
            lockup.TryGetProperty("metadata", out JsonElement metadataElement)
            && metadataElement.TryGetProperty(
                "lockupMetadataViewModel",
                out JsonElement lockupMetadata
            )
        )
        {
            if (
                lockupMetadata.TryGetProperty("title", out JsonElement titleElement)
                && titleElement.TryGetProperty("content", out JsonElement titleContent)
            )
            {
                title = titleContent.GetString();
            }

            if (
                lockupMetadata.TryGetProperty("metadata", out JsonElement inner)
                && inner.TryGetProperty("contentMetadataViewModel", out JsonElement content)
                && content.TryGetProperty("metadataRows", out JsonElement rows)
                && rows.ValueKind == JsonValueKind.Array
            )
            {
                foreach (JsonElement row in rows.EnumerateArray())
                {
                    if (
                        !row.TryGetProperty("metadataParts", out JsonElement parts)
                        || parts.ValueKind != JsonValueKind.Array
                    )
                    {
                        continue;
                    }

                    foreach (JsonElement part in parts.EnumerateArray())
                    {
                        if (
                            part.TryGetProperty("text", out JsonElement partText)
                            && partText.TryGetProperty("content", out JsonElement partContent)
                            && partContent.GetString() is { Length: > 0 } text
                        )
                        {
                            metadata.Add(text);
                        }
                    }
                }
            }
        }

        bool isLive = string.Equals(
            badgeStyle,
            "THUMBNAIL_OVERLAY_BADGE_STYLE_LIVE",
            StringComparison.Ordinal
        );
        bool isPast = !isLive && badgeText is not null && TryParseDuration(badgeText, out _);
        bool isUpcoming = !isLive && !isPast && !string.IsNullOrWhiteSpace(badgeText);
        string? count = metadata.Count > 0 ? LeadingWholeNumber(metadata[0]) : null;
        long? scheduledStart = isUpcoming ? ScheduledStart(metadata) : null;

        byId[liveId!] = new(
            liveId!,
            isLive,
            isUpcoming,
            scheduledStart,
            isUpcoming ? null : count,
            title,
            thumbnailUrl,
            isPast && metadata.Count > 1 ? metadata[metadata.Count - 1] : null,
            isPast ? badgeText : null
        );
        order.Add(liveId!);
    }

    // "Scheduled for 12/22/26, 1:00 AM" or "Premieres 12/22/26, 1:00 AM" in UTC, as Unix seconds. YouTube puts a
    // narrow no-break space before AM and PM.
    private static long? ScheduledStart(List<string> metadata)
    {
        foreach (string text in metadata)
        {
            string? when =
                text.StartsWith("Scheduled for ", StringComparison.Ordinal)
                    ? text.Substring("Scheduled for ".Length)
                : text.StartsWith("Premieres ", StringComparison.Ordinal)
                    ? text.Substring("Premieres ".Length)
                : null;
            if (
                when is not null
                && DateTime.TryParseExact(
                    when.Replace('\u202F', ' ').Replace('\u00A0', ' '),
                    "M/d/yy, h:mm tt",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                    out DateTime start
                )
            )
            {
                return new DateTimeOffset(start, TimeSpan.Zero).ToUnixTimeSeconds();
            }
        }

        return null;
    }

    // A count written in full ("25,066", "25.066", "2310", "25 066") at the start of a localized text, as
    // digits only; an abbreviated count ("584K", "1,2 Mio.") gives none rather than a wrong number.
    private static string? LeadingWholeNumber(string text)
    {
        Match match = LeadingWholeNumberRegex().Match(text);
        return match.Success ? new string([.. match.Groups[1].Value.Where(char.IsDigit)]) : null;
    }

    private static string? ExtractOverlayStyle(JsonElement videoRenderer)
    {
        if (
            !videoRenderer.TryGetProperty("thumbnailOverlays", out JsonElement overlays)
            || overlays.ValueKind != JsonValueKind.Array
        )
        {
            return null;
        }

        foreach (JsonElement overlay in overlays.EnumerateArray())
        {
            if (
                overlay.TryGetProperty(
                    "thumbnailOverlayTimeStatusRenderer",
                    out JsonElement statusRenderer
                )
                && statusRenderer.TryGetProperty("style", out JsonElement styleElement)
                && styleElement.ValueKind == JsonValueKind.String
            )
            {
                return styleElement.GetString();
            }
        }

        return null;
    }

    /// <summary>
    /// Best-effort classification for inaccessible live pages (members-only / login-required / unplayable).
    /// Returns null when no known inaccessible marker is found.
    /// </summary>
    public static string? DetectInaccessibleLiveReason(string raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return null;
        }

        bool hasUnplayableStatus =
            raw.IndexOf(
                "\"playabilityStatus\":{\"status\":\"UNPLAYABLE\"",
                StringComparison.Ordinal
            ) >= 0
            || raw.IndexOf("\"status\":\"UNPLAYABLE\"", StringComparison.Ordinal) >= 0;
        bool hasMembersOnlyMarker =
            raw.IndexOf("playerLegacyDesktopYpcOfferRenderer", StringComparison.OrdinalIgnoreCase)
                >= 0
            || raw.IndexOf("BADGE_STYLE_TYPE_MEMBERS_ONLY", StringComparison.OrdinalIgnoreCase) >= 0
            || raw.IndexOf("SPONSORSHIP_STAR", StringComparison.OrdinalIgnoreCase) >= 0;
        if (hasUnplayableStatus && hasMembersOnlyMarker)
        {
            return "members-only";
        }

        // Observed 2026-11-17 on live streams with chat turned off: the conversation bar carries an availability
        // message ("Chat is disabled for this live stream.") where a live chat has its liveChatRenderer. A members-only
        // page carries the same message and is caught above.
        bool isChatDisabled =
            raw.IndexOf(
                "\"conversationBarRenderer\":{\"availabilityMessage\"",
                StringComparison.Ordinal
            ) >= 0
            && raw.IndexOf("\"liveChatRenderer\"", StringComparison.Ordinal) < 0;

        if (raw.IndexOf("\"status\":\"LOGIN_REQUIRED\"", StringComparison.Ordinal) >= 0)
        {
            // Behind the sign-in check only the player is refused; signing in would not bring a chat that is off.
            return isChatDisabled ? "chat-disabled" : "login-required";
        }

        if (hasUnplayableStatus)
        {
            return "unplayable";
        }

        if (raw.IndexOf("\"status\":\"ERROR\"", StringComparison.Ordinal) >= 0)
        {
            return "error";
        }

        return isChatDisabled ? "chat-disabled" : null;
    }

    private static string? ExtractViewCountText(JsonElement videoRenderer)
    {
        if (
            videoRenderer.TryGetProperty("shortViewCountText", out JsonElement shortViewCount)
            && TryReadTextFromRunsOrSimple(shortViewCount, out string? shortText)
        )
        {
            return shortText;
        }

        return
            videoRenderer.TryGetProperty("viewCountText", out JsonElement viewCount)
            && TryReadTextFromRunsOrSimple(viewCount, out string? viewText)
            ? viewText
            : null;
    }

    private static long? ExtractUpcomingStartTime(JsonElement videoRenderer)
    {
        if (
            !videoRenderer.TryGetProperty("upcomingEventData", out JsonElement upcomingData)
            || upcomingData.ValueKind != JsonValueKind.Object
            || !upcomingData.TryGetProperty("startTime", out JsonElement startTimeElement)
            || startTimeElement.ValueKind != JsonValueKind.String
        )
        {
            return null;
        }

        return long.TryParse(startTimeElement.GetString(), out long parsedStart)
            ? parsedStart
            : null;
    }

    private static bool TryReadTextFromRunsOrSimple(JsonElement element, out string? text)
    {
        text = null;

        if (
            element.TryGetProperty("simpleText", out JsonElement simpleText)
            && simpleText.ValueKind == JsonValueKind.String
        )
        {
            text = simpleText.GetString();
            return !string.IsNullOrWhiteSpace(text);
        }

        if (
            !element.TryGetProperty("runs", out JsonElement runs)
            || runs.ValueKind != JsonValueKind.Array
        )
        {
            return false;
        }

        List<string> parts = [];
        foreach (JsonElement run in runs.EnumerateArray())
        {
            if (
                run.TryGetProperty("text", out JsonElement textElement)
                && textElement.ValueKind == JsonValueKind.String
            )
            {
                string? part = textElement.GetString();
                if (!string.IsNullOrEmpty(part))
                {
                    parts.Add(part!);
                }
            }
        }

        if (parts.Count == 0)
        {
            return false;
        }

        text = string.Concat(parts);
        return !string.IsNullOrWhiteSpace(text);
    }

    private static string? ExtractJsonObjectAfterMarker(string raw, string marker)
    {
        int markerIndex = raw.IndexOf(marker, StringComparison.Ordinal);
        if (markerIndex < 0)
        {
            return null;
        }

        int equalsIndex = raw.IndexOf('=', markerIndex);
        if (equalsIndex < 0)
        {
            return null;
        }

        int start = raw.IndexOf('{', equalsIndex);
        if (start < 0)
        {
            return null;
        }

        bool inString = false;
        bool escaping = false;
        int depth = 0;

        for (int i = start; i < raw.Length; i++)
        {
            char ch = raw[i];

            if (inString)
            {
                if (escaping)
                {
                    escaping = false;
                    continue;
                }

                if (ch == '\\')
                {
                    escaping = true;
                    continue;
                }

                if (ch == '"')
                {
                    inString = false;
                }

                continue;
            }

            if (ch == '"')
            {
                inString = true;
                continue;
            }

            if (ch == '{')
            {
                depth++;
                continue;
            }

            if (ch != '}')
            {
                continue;
            }

            depth--;
            if (depth == 0)
            {
                return raw.Substring(start, i - start + 1);
            }
        }

        return null;
    }

    private static string? TryExtractViewCountText(string window)
    {
        Match shortText = StreamsShortViewCountSimpleTextRegex().Match(window);
        if (shortText.Success)
        {
            return shortText.Groups[1].Value;
        }

        Match viewText = StreamsViewCountSimpleTextRegex().Match(window);
        if (viewText.Success)
        {
            return viewText.Groups[1].Value;
        }

        Match shortRunText = StreamsShortViewCountRunRegex().Match(window);
        return shortRunText.Success ? shortRunText.Groups[1].Value : null;
    }

    private static long? MergeUpcomingStartTime(long? left, long? right)
    {
        if (!left.HasValue)
        {
            return right;
        }

        if (!right.HasValue)
        {
            return left;
        }

        return Math.Min(left.Value, right.Value);
    }

    private static string? TryGetGroupValue(Match match, int groupIndex) =>
        match.Success ? match.Groups[groupIndex].Value : null;

    /// <summary>
    /// Extracts the relevant message renderer from a polymorphic item container.
    /// </summary>
    private static MessageRendererBase? GetBaseRenderer(AddChatItemActionItem? item) =>
        item switch
        {
            { LiveChatPaidMessageRenderer: not null } => item.LiveChatPaidMessageRenderer,
            { LiveChatPaidStickerRenderer: not null } => item.LiveChatPaidStickerRenderer,
            { LiveChatMembershipItemRenderer: not null } => item.LiveChatMembershipItemRenderer,
            { LiveChatSponsorshipsGiftPurchaseAnnouncementRenderer: not null } =>
                item.LiveChatSponsorshipsGiftPurchaseAnnouncementRenderer,
            { LiveChatSponsorshipsGiftRedemptionAnnouncementRenderer: not null } =>
                item.LiveChatSponsorshipsGiftRedemptionAnnouncementRenderer,
            { LiveChatTextMessageRenderer: not null } => item.LiveChatTextMessageRenderer,
            // PlaceholderItemRenderer doesn't inherit from Base and isn't handled here
            _ => null,
        };

    private static AddChatItemActionItem? GetTickerBackedAddChatItem(Action action)
    {
        AddLiveChatTickerItemActionItem? tickerItem = action.AddLiveChatTickerItemAction?.Item;
        if (tickerItem == null)
        {
            return null;
        }

        LiveChatPaidMessageRenderer? paidRenderer = tickerItem
            .LiveChatTickerPaidMessageItemRenderer
            ?.ShowItemEndpoint
            ?.ShowLiveChatItemEndpoint
            ?.Renderer
            ?.LiveChatPaidMessageRenderer;
        if (paidRenderer != null)
        {
            return new AddChatItemActionItem { LiveChatPaidMessageRenderer = paidRenderer };
        }

        LiveChatMembershipItemRenderer? membershipRenderer = tickerItem
            .LiveChatTickerSponsorItemRenderer
            ?.ShowItemEndpoint
            ?.ShowLiveChatItemEndpoint
            ?.Renderer
            ?.LiveChatMembershipItemRenderer;
        if (membershipRenderer != null)
        {
            return new AddChatItemActionItem
            {
                LiveChatMembershipItemRenderer = membershipRenderer,
            };
        }

        LiveChatSponsorshipsGiftPurchaseAnnouncementRenderer? giftPurchaseRenderer = tickerItem
            .LiveChatTickerSponsorItemRenderer
            ?.ShowItemEndpoint
            ?.ShowLiveChatItemEndpoint
            ?.Renderer
            ?.LiveChatSponsorshipsGiftPurchaseAnnouncementRenderer;
        if (giftPurchaseRenderer != null)
        {
            return new AddChatItemActionItem
            {
                LiveChatSponsorshipsGiftPurchaseAnnouncementRenderer = giftPurchaseRenderer,
            };
        }

        LiveChatPaidStickerRenderer? paidStickerRenderer = tickerItem
            .LiveChatTickerPaidStickerItemRenderer
            ?.ShowItemEndpoint
            ?.ShowLiveChatItemEndpoint
            ?.Renderer
            ?.LiveChatPaidStickerRenderer;
        return paidStickerRenderer != null
            ? new AddChatItemActionItem { LiveChatPaidStickerRenderer = paidStickerRenderer }
            : null;
    }

    /// <summary>
    /// Converts a MessageRun (internal model) to a MessagePart (contract model).
    /// </summary>
    public static Contracts.Models.MessagePart ToMessagePart(this Models.Response.MessageRun run) =>
        run switch
        {
            Models.Response.MessageText { Text: not null } textRun => new Contracts.Models.TextPart
            {
                Text = textRun.Text,
                Bold = textRun.Bold,
                Italics = textRun.Italics,
                IsDeemphasized = textRun.Deemphasize,
                TextColor = textRun.TextColor?.ToHex6Color(),
            },
            Models.Response.MessageEmoji { Emoji: not null } emojiRun =>
                new Contracts.Models.EmojiPart
                {
                    Url = emojiRun.Emoji.Image?.Thumbnails?.LastOrDefault()?.Url ?? string.Empty,
                    IsCustomEmoji = emojiRun.Emoji.IsCustomEmoji,
                    Alt = emojiRun.Emoji.Shortcuts?.FirstOrDefault()
                        ?? emojiRun.Emoji.SearchTerms?.FirstOrDefault(),
                    EmojiText = emojiRun.Emoji.IsCustomEmoji
                        ? (
                            emojiRun.Emoji.Shortcuts?.FirstOrDefault()
                            ?? emojiRun.Emoji.SearchTerms?.FirstOrDefault()
                            ?? $"[:{emojiRun.Emoji.EmojiId}:]"
                        )
                        : (emojiRun.Emoji.EmojiId ?? string.Empty),
                },
            // Fallback for unknown or null-property run types
            _ => new Contracts.Models.TextPart { Text = "[Unknown Message Part]" },
        };

    /// <summary>
    /// Converts an array of MessageRun (internal) to MessagePart[] (contract).
    /// </summary>
    public static Contracts.Models.MessagePart[] ToMessageParts(
        this IEnumerable<Models.Response.MessageRun>? runs
    ) => runs?.Select(r => r.ToMessagePart()).ToArray() ?? []; // Ensure call uses corrected ToMessagePart

    /// <summary>
    /// Parses the primary amount/currency string into numeric value and symbol/code.
    /// </summary>
    private static (decimal AmountValue, string? Currency) ParseAmount(string? amountString) =>
        CurrencyParser.Parse(amountString);

    // YouTube keeps numbers and handles in runs of their own in every language (checked in en, es, ja and de on
    // 2026-11-17): "Member for ", "68", " months"; "Sent ", "5", " … gift memberships" / "… を ", "5", " 個贈りました";
    // "received a gift membership by ", "@name" / "さんが ", "@name", " さんから…". Reading those runs instead of
    // the sentence keeps the values right whatever language the texts come in.
    // The value is the one run made only of digits; separators and bidi controls around it are ignored, digits in
    // any script count (Bengali, Persian, Devanagari and Burmese texts use their own). With two such runs (a channel
    // named only with digits) the runs cannot tell which one is the value, so null.
    private static int? NumberFromRuns(IEnumerable<Models.Response.MessageRun>? runs)
    {
        int? found = null;
        foreach (
            Models.Response.MessageText run in runs?.OfType<Models.Response.MessageText>() ?? []
        )
        {
            if (ParseWholeNumber(run.Text, wholeText: true) is not { } value)
            {
                continue;
            }

            if (found is not null)
            {
                return null;
            }

            found = value;
        }

        return found;
    }

    // The first number written anywhere in a text, in any script: "Member for 1 month", "عضو به‌مدت ۱ ماه".
    private static int? FirstNumberInText(string? text) => ParseWholeNumber(text, wholeText: false);

    private static int? ParseWholeNumber(string? text, bool wholeText)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        long value = 0;
        bool inNumber = false;
        bool done = false;
        foreach (char c in text!)
        {
            double digit = char.IsDigit(c) ? char.GetNumericValue(c) : -1;
            if (digit >= 0 && !done)
            {
                value = (value * 10) + (long)digit;
                inNumber = true;
                if (value > int.MaxValue)
                {
                    return null;
                }
            }
            else if (inNumber && c is ',' or '.' or '\'' or '\u00a0' or '\u202f' or ' ' or '\u066c')
            {
                // Group separator inside a number; a separator after the last digit ends nothing.
            }
            else if (char.IsWhiteSpace(c) || char.GetUnicodeCategory(c) == UnicodeCategory.Format)
            {
                done |= inNumber;
            }
            else if (wholeText)
            {
                return null;
            }
            else if (inNumber)
            {
                done = true;
            }
        }

        return inNumber ? (int)value : null;
    }

    private static string? HandleFromRuns(IEnumerable<Models.Response.MessageRun>? runs) =>
        runs
            ?.OfType<Models.Response.MessageText>()
            .Select(static run => run.Text?.Trim())
            .FirstOrDefault(static text => text is { Length: > 1 } && text[0] == '@');

    private static string? TryExtractTierNameFromHeaderSubtextRuns(
        IEnumerable<Models.Response.MessageRun>? runs
    )
    {
        if (runs == null)
        {
            return null;
        }

        string? first = null;
        string? middle = null;
        string? last = null;
        int count = 0;
        foreach (Models.Response.MessageRun run in runs)
        {
            if (run is not Models.Response.MessageText textRun)
            {
                continue;
            }

            string? value = textRun.Text;
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            string nonNullValue = value!;

            count++;
            switch (count)
            {
                case 1:
                    first = nonNullValue;
                    break;
                case 2:
                    middle = nonNullValue.Trim();
                    break;
                case 3:
                    last = nonNullValue.Trim();
                    break;
                default:
                    return null;
            }
        }

        return count != 3 || first == null || middle == null || last == null ? null
            : middle.Length == 0 ? null
            : (last == "!" || last == "！") && first.EndsWith(" ", StringComparison.Ordinal)
                ? middle
            : null;
    }

    /// <summary>
    /// Converts a raw YouTube Action into a StreamWeaver ChatItem contract.
    /// </summary>
    public static Contracts.Models.ChatItem? ToChatItem(
        this Action action,
        TimeProvider? timeProvider = null
    )
    {
        if (action == null)
            throw new ArgumentNullException(nameof(action));

        bool isTickerAction = false;
        string? tickerOuterId = null;
        AddLiveChatTickerItemActionItem? tickerOuterItem = null;
        AddChatItemActionItem? item = action.AddChatItemAction?.Item;
        if (item == null)
        {
            item = GetTickerBackedAddChatItem(action);
            isTickerAction = item != null;
            if (isTickerAction)
            {
                tickerOuterItem = action.AddLiveChatTickerItemAction?.Item;
                tickerOuterId = tickerOuterItem?.LiveChatTickerSponsorItemRenderer?.Id
                    ?? tickerOuterItem?.LiveChatTickerPaidMessageItemRenderer?.Id
                    ?? tickerOuterItem?.LiveChatTickerPaidStickerItemRenderer?.Id;
            }
        }

        if (item == null)
            return null;

        MessageRendererBase? baseRenderer = GetBaseRenderer(item);

        if (baseRenderer == null)
        {
            // Handle placeholder/skipped types if needed
            return null;
        }

        // --- Author & Badges ---
        // For ticker items the outer renderer carries extra author fields not present
        // on the nested show-item renderer, so we resolve them as fallbacks.
        // authorUsername is the primary source; authorPhoto.accessibility.accessibilityData.label
        // carries the same @handle as a secondary path (observed on all ticker paid-message outer items).
        string? tickerChannelHandle = tickerOuterItem
            ?.LiveChatTickerPaidMessageItemRenderer
            ?.AuthorUsername
            ?.Text
            ?? tickerOuterItem
                ?.LiveChatTickerPaidMessageItemRenderer
                ?.AuthorPhoto
                ?.Accessibility
                ?.AccessibilityData
                ?.Label;
        string? tickerChannelId = tickerOuterItem
            ?.LiveChatTickerPaidMessageItemRenderer
            ?.AuthorExternalChannelId
            ?? tickerOuterItem?.LiveChatTickerSponsorItemRenderer?.AuthorExternalChannelId
            ?? tickerOuterItem?.LiveChatTickerPaidStickerItemRenderer?.AuthorExternalChannelId;
        ThumbnailList? tickerThumbnailList = tickerOuterItem
            ?.LiveChatTickerPaidMessageItemRenderer
            ?.AuthorPhoto
            ?? tickerOuterItem?.LiveChatTickerSponsorItemRenderer?.SponsorPhoto
            ?? tickerOuterItem?.LiveChatTickerPaidStickerItemRenderer?.AuthorPhoto;

        Contracts.Models.Author author = new() // Use contract type
        {
            Name = baseRenderer.AuthorName?.Text ?? "Unknown Author",
            ChannelId = baseRenderer.AuthorExternalChannelId ?? tickerChannelId ?? string.Empty,
            Thumbnail = baseRenderer.AuthorPhoto?.Thumbnails?.ToImage(baseRenderer.AuthorName?.Text)
                ?? tickerThumbnailList?.Thumbnails?.ToImage(baseRenderer.AuthorName?.Text),
            ChannelHandle = tickerChannelHandle,
        };

        bool isMembershipBadge = false;
        bool isVerified = false;
        bool isOwner = false;
        bool isModerator = false;
        Contracts.Models.Badge? authorBadge = null; // Use contract type

        if (baseRenderer.AuthorBadges != null)
        {
            foreach (AuthorBadgeContainer badgeContainer in baseRenderer.AuthorBadges)
            {
                if (badgeContainer.LiveChatAuthorBadgeRenderer?.CustomThumbnail != null) // Membership badges
                {
                    isMembershipBadge = true;
                    authorBadge ??= new Contracts.Models.Badge // Use contract type
                    {
                        Thumbnail =
                            badgeContainer.LiveChatAuthorBadgeRenderer?.CustomThumbnail.Thumbnails?.ToImage(
                                badgeContainer.LiveChatAuthorBadgeRenderer?.Tooltip
                            ),
                        Label = badgeContainer.LiveChatAuthorBadgeRenderer?.Tooltip
                            ?? badgeContainer
                                .LiveChatAuthorBadgeRenderer
                                ?.Accessibility
                                ?.AccessibilityData
                                ?.Label
                            ?? "Member",
                    };
                }
                else // Standard badges
                {
                    switch (badgeContainer.LiveChatAuthorBadgeRenderer?.Icon?.IconType)
                    {
                        case "OWNER":
                            isOwner = true;
                            break;
                        case "VERIFIED":
                            isVerified = true;
                            break;
                        case "MODERATOR":
                            isModerator = true;
                            break;
                    }
                }
            }
        }

        author.Badge = authorBadge;

        // --- Message Content ---
        Contracts.Models.MessagePart[] messageParts = []; // Use contract type
        int? viewerLeaderboardRank = null;
        if (item.LiveChatTextMessageRenderer?.Message?.Runs != null)
        {
            messageParts = item.LiveChatTextMessageRenderer.Message.Runs.ToMessageParts();

            string? rankTitle = item
                .LiveChatTextMessageRenderer.BeforeContentButtons?.FirstOrDefault()
                ?.ButtonViewModel?.Title;
            if (
                rankTitle is string rankTitleValue
                && !string.IsNullOrWhiteSpace(rankTitleValue)
                && rankTitleValue.StartsWith("#", StringComparison.Ordinal)
            )
            {
                string rankValue = rankTitleValue.Substring(1);
                if (int.TryParse(rankValue, out int rank))
                {
                    viewerLeaderboardRank = rank;
                }
            }
        }
        else if (item.LiveChatPaidMessageRenderer?.Message?.Runs != null) // Paid message content
        {
            messageParts = item.LiveChatPaidMessageRenderer.Message.Runs.ToMessageParts();
        }

        // Leaderboard rank from paid message's leaderboardBadge field (e.g. "#1").
        // This is a direct rank string, present on ~5% of super chats.
        if (viewerLeaderboardRank == null)
        {
            string? badgeTitle = item.LiveChatPaidMessageRenderer
                ?.LeaderboardBadge
                ?.ButtonViewModel
                ?.Title;
            if (
                badgeTitle is not null
                && badgeTitle.StartsWith("#", StringComparison.Ordinal)
                && int.TryParse(badgeTitle.Substring(1), out int badgeRank)
            )
            {
                viewerLeaderboardRank = badgeRank;
            }
        }

        // --- Super Chat / Sticker Details ---
        Contracts.Models.Superchat? superchatDetails = null; // Use contract type
        if (item.LiveChatPaidMessageRenderer != null)
        {
            LiveChatPaidMessageRenderer paidRenderer = item.LiveChatPaidMessageRenderer;
            (decimal amountValue, string? currency) = ParseAmount(
                paidRenderer.PurchaseAmountText?.Text
            );
            superchatDetails = new Contracts.Models.Superchat // Use contract type
            {
                AmountString = paidRenderer.PurchaseAmountText?.Text ?? string.Empty,
                AmountValue = amountValue,
                Currency = currency,
                BodyBackgroundColor = paidRenderer.BodyBackgroundColor.ToHex6Color() ?? "000000",
                HeaderBackgroundColor = paidRenderer.HeaderBackgroundColor.ToHex6Color(),
                HeaderTextColor = paidRenderer.HeaderTextColor.ToHex6Color(),
                BodyTextColor = paidRenderer.BodyTextColor.ToHex6Color(),
                AuthorNameTextColor = paidRenderer.AuthorNameTextColor.ToHex6Color(),
                Sticker = null,
                ReplyCountEntityKey = paidRenderer
                    .ReplyButton
                    ?.PdgReplyButtonViewModel
                    ?.ReplyCountEntityKey,
            };
        }
        else if (item.LiveChatPaidStickerRenderer != null)
        {
            LiveChatPaidStickerRenderer stickerRenderer = item.LiveChatPaidStickerRenderer;
            (decimal amountValue, string? currency) = ParseAmount(
                stickerRenderer.PurchaseAmountText?.Text
            );
            superchatDetails = new Contracts.Models.Superchat // Use contract type
            {
                AmountString = stickerRenderer.PurchaseAmountText?.Text ?? string.Empty,
                AmountValue = amountValue,
                Currency = currency,
                BodyBackgroundColor = stickerRenderer.BackgroundColor.ToHex6Color() ?? "000000",
                AuthorNameTextColor = stickerRenderer.AuthorNameTextColor.ToHex6Color(),
                Sticker = stickerRenderer.Sticker?.Thumbnails?.ToImage(
                    stickerRenderer.Sticker?.Accessibility?.AccessibilityData?.Label
                ),
            };
        }

        // --- Membership Details ---
        MembershipDetails? membershipInfo = null;
        switch (baseRenderer)
        {
            case LiveChatMembershipItemRenderer membershipItem:
                if (membershipItem.Message?.Runs != null)
                {
                    messageParts = membershipItem.Message.Runs.ToMessageParts();
                }
                else if (membershipItem.HeaderSubtext?.Runs != null)
                {
                    // Preserve structured welcome/system text parts as fallback.
                    messageParts = membershipItem.HeaderSubtext.Runs.ToMessageParts();
                }

                string? levelNameFromBadge = baseRenderer
                    .AuthorBadges?.FirstOrDefault(b =>
                        b.LiveChatAuthorBadgeRenderer?.CustomThumbnail != null
                    )
                    ?.LiveChatAuthorBadgeRenderer?.Tooltip;
                if (string.IsNullOrWhiteSpace(levelNameFromBadge))
                {
                    levelNameFromBadge = baseRenderer
                        .AuthorBadges?.FirstOrDefault(b =>
                            b.LiveChatAuthorBadgeRenderer?.CustomThumbnail != null
                        )
                        ?.LiveChatAuthorBadgeRenderer?.Accessibility?.AccessibilityData?.Label;
                }

                // Correctly parse HeaderSubtext when it has runs
                string? parsedHeaderSubtext = membershipItem.HeaderSubtext?.SimpleText; // Try simple text first
                if (
                    string.IsNullOrEmpty(parsedHeaderSubtext)
                    && membershipItem.HeaderSubtext?.Runs != null
                )
                {
                    // If simple text is null/empty but runs exist, combine them
                    parsedHeaderSubtext = membershipItem
                        .HeaderSubtext.Runs.ToMessageParts()
                        .ToSimpleString();
                }

                membershipInfo = new()
                {
                    LevelName = "Member",
                    MembershipBadgeLabel = levelNameFromBadge,
                    HeaderSubtext = parsedHeaderSubtext, // Use the correctly parsed subtext
                    HeaderPrimaryText = membershipItem
                        .HeaderPrimaryText?.Runs?.ToMessageParts()
                        ?.ToSimpleString(),
                };

                bool isGenericOrNonTierBadge =
                    string.Equals(
                        membershipInfo.LevelName,
                        "Member",
                        StringComparison.OrdinalIgnoreCase
                    )
                    || string.Equals(
                        membershipInfo.LevelName,
                        "New member",
                        StringComparison.OrdinalIgnoreCase
                    );
                bool badgeIndicatesNew =
                    levelNameFromBadge?.IndexOf("new member", StringComparison.OrdinalIgnoreCase)
                    >= 0;

                // Adjust New Member Detection to also check the parsedHeaderSubtext for "Welcome"
                if (
                    membershipInfo.HeaderPrimaryText?.StartsWith(
                        "Welcome",
                        StringComparison.OrdinalIgnoreCase
                    ) == true
                    || membershipInfo.HeaderSubtext?.StartsWith(
                        "New member",
                        StringComparison.OrdinalIgnoreCase
                    ) == true
                    || membershipInfo.HeaderSubtext?.StartsWith(
                        "Welcome to",
                        StringComparison.OrdinalIgnoreCase
                    ) == true // Check for "Welcome to" in HeaderSubtext
                    || badgeIndicatesNew
                )
                {
                    membershipInfo.EventType = Contracts.Models.MembershipEventType.New;

                    string? tierFromRuns = TryExtractTierNameFromHeaderSubtextRuns(
                        membershipItem.HeaderSubtext?.Runs
                    );
                    if (!string.IsNullOrWhiteSpace(tierFromRuns))
                    {
                        membershipInfo.LevelName = tierFromRuns!;
                    }

                    // Attempt to parse level name from full text if still generic.
                    if (isGenericOrNonTierBadge)
                    {
                        if (!string.IsNullOrEmpty(membershipInfo.HeaderSubtext))
                        {
                            // Regex for "Welcome to {LevelName}!" in HeaderSubtext
                            Match subtextLevelMatch = NewMemberLevelFromSubtextRegex()
                                .Match(membershipInfo.HeaderSubtext);
                            if (subtextLevelMatch.Success)
                            {
                                membershipInfo.LevelName = subtextLevelMatch.Groups[1].Value.Trim();
                            }
                        }

                        // Fallback to HeaderPrimaryText if not found in HeaderSubtext
                        if (!string.IsNullOrEmpty(membershipInfo.HeaderPrimaryText))
                        {
                            Match primaryTextLevelMatch = NewMemberLevelRegex()
                                .Match(membershipInfo.HeaderPrimaryText);
                            if (primaryTextLevelMatch.Success)
                            {
                                membershipInfo.LevelName = primaryTextLevelMatch
                                    .Groups[1]
                                    .Value.Trim();
                            }
                        }
                    }
                }
                else if (
                    membershipInfo.HeaderSubtext?.StartsWith(
                        "Upgraded membership to",
                        StringComparison.OrdinalIgnoreCase
                    ) == true
                )
                {
                    membershipInfo.EventType = Contracts.Models.MembershipEventType.Upgraded;

                    // Try runs first (e.g. ["Upgraded membership to ", "Rat Boss!", "!"])
                    string? tierFromRuns = TryExtractTierNameFromHeaderSubtextRuns(
                        membershipItem.HeaderSubtext?.Runs
                    );
                    if (!string.IsNullOrWhiteSpace(tierFromRuns))
                    {
                        membershipInfo.LevelName = tierFromRuns!;
                    }
                    else if (!string.IsNullOrEmpty(membershipInfo.HeaderSubtext))
                    {
                        // Regex fallback for simpleText shape: "Upgraded membership to {TierName}!"
                        // The greedy .+ correctly captures tier names that themselves end with "!" (e.g. "Rat Boss!").
                        Match upgradeMatch = UpgradedMemberLevelFromSubtextRegex()
                            .Match(membershipInfo.HeaderSubtext);
                        if (upgradeMatch.Success)
                        {
                            membershipInfo.LevelName = upgradeMatch.Groups[1].Value.Trim();
                        }
                    }
                }
                else if (
                    membershipInfo.HeaderPrimaryText?.IndexOf(
                        "member for",
                        StringComparison.OrdinalIgnoreCase
                    ) >= 0
                    // In any language, only a milestone carries a primary header line ("Member for 1 month").
                    || !string.IsNullOrWhiteSpace(membershipInfo.HeaderPrimaryText)
                )
                {
                    membershipInfo.EventType = Contracts.Models.MembershipEventType.Milestone;
                    // Milestone membership events typically include the membership tier/level name in HeaderSubtext.
                    if (!string.IsNullOrWhiteSpace(membershipInfo.HeaderSubtext))
                    {
                        membershipInfo.LevelName = membershipInfo.HeaderSubtext!.Trim();
                    }

                    Match monthsMatch = MilestoneMonthsRegex()
                        .Match(membershipInfo.HeaderPrimaryText ?? string.Empty);
                    if (
                        (
                            NumberFromRuns(membershipItem.HeaderPrimaryText?.Runs)
                            ?? FirstNumberInText(membershipInfo.HeaderPrimaryText)
                        ) is
                        { } monthsFromRuns
                    )
                    {
                        membershipInfo.MilestoneMonths = monthsFromRuns;
                    }
                    else if (
                        monthsMatch.Success
                        && int.TryParse(monthsMatch.Groups[1].Value, out int months)
                    )
                    {
                        membershipInfo.MilestoneMonths = months;
                    }
                }

                break;

            case LiveChatSponsorshipsGiftPurchaseAnnouncementRenderer giftPurchase:
                levelNameFromBadge = baseRenderer
                    .AuthorBadges?.FirstOrDefault(b =>
                        b.LiveChatAuthorBadgeRenderer?.CustomThumbnail != null
                    )
                    ?.LiveChatAuthorBadgeRenderer?.Tooltip;

                // *** Update Author for Gift Purchase Event ***
                // The author of the *event* is the gifter, whose details are in the header
                LiveChatSponsorshipsHeaderRenderer? gifterHeader = giftPurchase
                    .Header
                    ?.LiveChatSponsorshipsHeaderRenderer;
                if (gifterHeader != null)
                {
                    author.Name = gifterHeader.AuthorName?.Text ?? author.Name;
                    author.Thumbnail = gifterHeader.AuthorPhoto?.Thumbnails.ToImage(author.Name);

                    // Re-evaluate badges based on the gifter's header info
                    isMembershipBadge = false; // Reset badge flags for gifter
                    isVerified = false;
                    isOwner = false;
                    isModerator = false;
                    authorBadge = null; // Reset badge object

                    if (gifterHeader.AuthorBadges != null)
                    {
                        foreach (AuthorBadgeContainer badgeContainer in gifterHeader.AuthorBadges)
                        {
                            if (badgeContainer.LiveChatAuthorBadgeRenderer?.CustomThumbnail != null) // Membership badges
                            {
                                isMembershipBadge = true;
                                authorBadge ??= new Contracts.Models.Badge // Use contract type
                                {
                                    Thumbnail =
                                        badgeContainer.LiveChatAuthorBadgeRenderer?.CustomThumbnail.Thumbnails?.ToImage(
                                            badgeContainer.LiveChatAuthorBadgeRenderer?.Tooltip
                                        ),
                                    Label = badgeContainer.LiveChatAuthorBadgeRenderer?.Tooltip
                                        ?? badgeContainer
                                            .LiveChatAuthorBadgeRenderer
                                            ?.Accessibility
                                            ?.AccessibilityData
                                            ?.Label
                                        ?? "Member",
                                };
                            }
                            else // Standard badges
                            {
                                switch (badgeContainer.LiveChatAuthorBadgeRenderer?.Icon?.IconType)
                                {
                                    case "OWNER":
                                        isOwner = true;
                                        break;
                                    case "VERIFIED":
                                        isVerified = true;
                                        break;
                                    case "MODERATOR":
                                        isModerator = true;
                                        break;
                                }
                            }
                        }
                    }

                    author.Badge = authorBadge; // Assign gifter's badge
                }

                membershipInfo = new()
                {
                    LevelName = "Member",
                    MembershipBadgeLabel = levelNameFromBadge,
                    EventType = Contracts.Models.MembershipEventType.GiftPurchase,
                    HeaderPrimaryText = gifterHeader
                        ?.PrimaryText?.Runs?.ToMessageParts()
                        ?.ToSimpleString(),
                    GifterUsername = author.Name, // We just populated author with gifter info
                };

                // *** Updated Gift Count Parsing Logic ***
                if (membershipInfo.HeaderPrimaryText != null)
                {
                    int giftCount = 0; // Default to 0
                    // Try the new "Sent X ..." format first
                    Match giftMatch = GiftedSentCountRegex()
                        .Match(membershipInfo.HeaderPrimaryText);

                    if (!giftMatch.Success)
                    {
                        // If new format fails, try the old "gifted X ..." format
                        giftMatch = GiftedCountRegex().Match(membershipInfo.HeaderPrimaryText);
                    }

                    if (NumberFromRuns(gifterHeader?.PrimaryText?.Runs) is { } countFromRuns)
                    {
                        giftCount = countFromRuns;
                    }
                    else if (giftMatch.Success)
                    {
                        string countStr = giftMatch.Groups[1].Value;
                        if (countStr.Equals("a", StringComparison.OrdinalIgnoreCase))
                        {
                            giftCount = 1;
                        }
                        else if (int.TryParse(countStr, out int count))
                        {
                            giftCount = count;
                        }
                    }
                    else if ( // Fallback for "a membership gift" or similar phrasing if regexes fail
                        membershipInfo.HeaderPrimaryText.IndexOf(
                            "gift", // Keep it general
                            StringComparison.OrdinalIgnoreCase
                        ) >= 0
                    )
                    {
                        giftCount = 1; // Default to 1 if text implies a single gift
                    }

                    membershipInfo.GiftCount = giftCount; // Assign the determined count
                }

                break;

            case LiveChatSponsorshipsGiftRedemptionAnnouncementRenderer giftRedemption:
                levelNameFromBadge = baseRenderer
                    .AuthorBadges?.FirstOrDefault(b =>
                        b.LiveChatAuthorBadgeRenderer?.CustomThumbnail != null
                    )
                    ?.LiveChatAuthorBadgeRenderer?.Tooltip;

                // Author of this event *is* the recipient (already parsed)
                membershipInfo = new()
                {
                    LevelName = "Member",
                    MembershipBadgeLabel = levelNameFromBadge,
                    EventType = Contracts.Models.MembershipEventType.GiftRedemption,
                    HeaderPrimaryText = giftRedemption
                        .Message?.Runs?.ToMessageParts()
                        ?.ToSimpleString(), // Usually "Welcome!" or similar
                    RecipientUsername = author.Name, // Author of this event is the recipient
                };

                if (giftRedemption.Message?.Runs != null)
                {
                    messageParts = giftRedemption.Message.Runs.ToMessageParts();
                }

                // Attempt to extract gifter name from the message runs (often the last part)
                MessageText? relevantText = (MessageText?)(
                    giftRedemption.Message?.Runs?.LastOrDefault(r => r is MessageText)
                );
                string? gifterName = relevantText?.Text?.Trim(); // Get first text part

                if (
                    giftRedemption.Message?.Runs?.LastOrDefault(r => r is MessageText)
                    is MessageText mt
                )
                {
                    gifterName = mt.Text?.Trim();
                    // More robust check: sometimes it's "[GifterName] gifted you..."
                    Match gifterMatch = GiftRedemptionGifterRegex()
                        .Match(membershipInfo.HeaderPrimaryText ?? "");
                    if (gifterMatch.Success)
                    {
                        gifterName = gifterMatch.Groups[1].Value.Trim();
                    }
                }

                membershipInfo.GifterUsername = HandleFromRuns(giftRedemption.Message?.Runs)
                    ?? gifterName;
                break;
        }

        // --- Timestamp ---
        DateTimeOffset timestamp = (timeProvider ?? TimeProvider.System).GetUtcNow();
        if (long.TryParse(baseRenderer.TimestampUsec, out long timestampUsec))
        {
            timestamp = DateTimeOffset.FromUnixTimeMilliseconds(timestampUsec / 1000);
        }

        // --- Construct Final ChatItem (Using Contract Model) ---
        Contracts.Models.ChatItem chatItem = new() // Use contract type
        {
            Id = baseRenderer.Id ?? tickerOuterId ?? Guid.NewGuid().ToString(),
            Timestamp = timestamp,
            Author = author, // Assign the fully populated author object
            Message = messageParts,
            Superchat = superchatDetails,
            MembershipDetails = membershipInfo,
            IsVerified = isVerified,
            IsOwner = isOwner,
            IsModerator = isModerator,
            // Determine IsMembership based on if it's a membership event OR the author has a member badge
            IsMembership = membershipInfo != null || isMembershipBadge,
            ViewerLeaderboardRank = viewerLeaderboardRank,
            IsTicker = isTickerAction,
        };
        return chatItem;
    }

    /// <summary>
    /// Converts an array of image thumbnails (internal model) to an ImagePart (contract model).
    /// </summary>
    public static Contracts.Models.ImagePart? ToImage(
        this List<Thumbnail>? thumbnails,
        string? alt = null
    )
    {
        Thumbnail? thumbnail = thumbnails?.LastOrDefault();
        return thumbnail == null || thumbnail.Url == null
            ? null
            : new Contracts.Models.ImagePart { Url = thumbnail.Url, Alt = alt };
    }

    /// <summary>
    /// Converts a list of URL sources (e.g. IconSource.Sources) to an ImagePart (contract model).
    /// </summary>
    public static Contracts.Models.ImagePart? ToImage(
        this List<Source>? sources,
        string? alt = null
    )
    {
        Source? source = sources?.LastOrDefault();
        return source == null || source.Url == null
            ? null
            : new Contracts.Models.ImagePart { Url = source.Url, Alt = alt };
    }

    /// <summary>
    /// Parses the full API response to extract chat items and the next continuation token.
    /// </summary>
    public static (
        List<Contracts.Models.ChatItem> Items,
        string? Continuation
    ) ParseLiveChatResponse(LiveChatResponse? response, TimeProvider? timeProvider = null)
    {
        (
            List<(Contracts.Models.ChatItem Item, int ActionIndex)> indexedItems,
            string? continuation
        ) = ParseLiveChatResponseWithActionIndex(response, timeProvider);
        List<Contracts.Models.ChatItem> items = [.. indexedItems.Select(i => i.Item)];
        return (items, continuation);
    }

    /// <summary>
    /// Parses the full API response to extract chat items with their source action index
    /// and the next continuation token.
    /// </summary>
    public static (
        List<(Contracts.Models.ChatItem Item, int ActionIndex)> Items,
        string? Continuation
    ) ParseLiveChatResponseWithActionIndex(
        LiveChatResponse? response,
        TimeProvider? timeProvider = null
    )
    {
        List<Action>? actions = response?.ContinuationContents?.LiveChatContinuation?.Actions;
        List<(Contracts.Models.ChatItem Item, int ActionIndex)> items =
            actions == null ? [] : new(actions.Count);
        if (actions != null)
        {
            for (int i = 0; i < actions.Count; i++)
            {
                Contracts.Models.ChatItem? parsedItem = actions[i].ToChatItem(timeProvider);
                if (parsedItem != null)
                {
                    items.Add((parsedItem, i));
                }
            }
        }

        Continuation? nextContinuation =
            response?.ContinuationContents?.LiveChatContinuation?.Continuations?.FirstOrDefault();
        string? continuationToken = nextContinuation?.InvalidationContinuationData?.Continuation
            ?? nextContinuation?.TimedContinuationData?.Continuation;
        if (string.IsNullOrEmpty(continuationToken))
        {
            continuationToken = response?.InvalidationContinuationData?.Continuation;
        }

        return (items, continuationToken);
    }

    /// <summary>
    /// Extracts a <see cref="Contracts.Models.PollItem"/> from a poll-related action
    /// (<c>updateLiveChatPollAction</c> or <c>showLiveChatActionPanelAction</c>).
    /// Returns null if the action is not a poll action or is missing required fields.
    /// </summary>
    public static Contracts.Models.PollItem? ToPollItem(this Action action)
    {
        bool isNew = action.ShowLiveChatActionPanelAction != null;
        PollRenderer? pollRenderer = action.UpdateLiveChatPollAction?.PollToUpdate?.PollRenderer
            ?? action
                .ShowLiveChatActionPanelAction
                ?.PanelToShow
                ?.LiveChatActionPanelRenderer
                ?.Contents
                ?.PollRenderer;

        if (pollRenderer is null)
            return null;

        string? pollId = pollRenderer.LiveChatPollId;
        if (string.IsNullOrWhiteSpace(pollId))
            return null;

        // Extract choices
        List<Contracts.Models.PollChoice> choices = [];
        if (pollRenderer.Choices != null)
        {
            foreach (Models.Response.PollChoice choice in pollRenderer.Choices)
            {
                choices.Add(
                    new Contracts.Models.PollChoice
                    {
                        Text = choice.Text?.Runs?.ToMessageParts() ?? [],
                        IsSelected = choice.Selected,
                        VoteRatio = choice.VoteRatio,
                    }
                );
            }
        }

        // Extract creator handle and total-vote count from metadataText runs.
        // Typical format: ["@CreatorHandle", " • ", "just now", " • ", "1,234 votes"]
        string? creatorHandle = null;
        int? totalVotes = null;
        List<MessageRun>? metaRuns = pollRenderer.Header?.PollHeaderRenderer?.MetadataText?.Runs;
        if (metaRuns is { Count: > 0 })
        {
            creatorHandle = (metaRuns[0] as MessageText)?.Text?.Trim();
            if (metaRuns.Count > 1)
            {
                string? lastRunText = (metaRuns[metaRuns.Count - 1] as MessageText)?.Text?.Trim();
                totalVotes = ParseVoteCount(lastRunText);
            }
        }

        // Extract poll question (frequently empty in the wild)
        Contracts.Models.MessagePart[]? question = null;
        List<MessageRun>? questionRuns = pollRenderer
            .Header
            ?.PollHeaderRenderer
            ?.PollQuestion
            ?.Runs;
        if (questionRuns is { Count: > 0 })
        {
            Contracts.Models.MessagePart[] parts = questionRuns.ToMessageParts();
            if (parts.Length > 0)
                question = parts;
        }

        string? pollType = pollRenderer.Header?.PollHeaderRenderer?.LiveChatPollType;

        return new Contracts.Models.PollItem
        {
            PollId = pollId!,
            Question = question,
            CreatorHandle = creatorHandle,
            TotalVotes = totalVotes,
            Choices = choices,
            IsNew = isNew,
            PollType = pollType,
        };
    }

    /// <summary>
    /// Returns the poll ID from a <c>closeLiveChatActionPanelAction</c>, or null for other actions.
    /// </summary>
    public static string? ToClosedPollId(this Action action) =>
        action.CloseLiveChatActionPanelAction?.TargetPanelId;

    /// <summary>
    /// The chat mode change in an <c>addChatItemAction</c> carrying a <c>liveChatModeChangeMessageRenderer</c>, or null.
    /// </summary>
    public static Contracts.Models.ChatModeChangeItem? ToChatModeChange(
        this Action action,
        TimeProvider? timeProvider = null
    )
    {
        Models.Response.LiveChatModeChangeMessageRenderer? notice = action
            .AddChatItemAction
            ?.Item
            ?.LiveChatModeChangeMessageRenderer;
        if (notice is null || string.IsNullOrWhiteSpace(notice.Id))
        {
            return null;
        }

        string? iconType = notice.Icon?.IconType;
        return new Contracts.Models.ChatModeChangeItem
        {
            Id = notice.Id!,
            Timestamp = long.TryParse(notice.TimestampUsec, out long usec)
                ? DateTimeOffset.FromUnixTimeMilliseconds(usec / 1000)
                : (timeProvider ?? TimeProvider.System).GetUtcNow(),
            IconType = iconType,
            Mode = iconType switch
            {
                "TAB_SUBSCRIPTIONS" => Contracts.Models.ChatMode.SubscribersOnly,
                "LIVE" => Contracts.Models.ChatMode.LiveCommentary,
                "QUESTION_ANSWER" => Contracts.Models.ChatMode.Open,
                _ => Contracts.Models.ChatMode.Unknown,
            },
            Text = notice.Text?.Runs.ToMessageParts() ?? [],
            Subtext = notice.Subtext?.Runs.ToMessageParts() ?? [],
        };
    }

    /// <summary>
    /// Returns the target item ID from a <c>removeChatItemAction</c>, or null for other actions.
    /// </summary>
    public static string? ToDeletedItemId(this Action action) =>
        action.RemoveChatItemAction?.TargetItemId;

    /// <summary>
    /// Returns the external channel ID from <c>removeChatItemByAuthorAction</c> or
    /// <c>markChatItemsByAuthorAsDeletedAction</c>, or null if neither is present.
    /// </summary>
    public static string? ToDeletedByAuthorChannelId(this Action action) =>
        action.RemoveChatItemByAuthorAction?.ExternalChannelId
        ?? action.MarkChatItemsByAuthorAsDeletedAction?.ExternalChannelId;

    /// <summary>
    /// Extracts a <see cref="Contracts.Models.BannerItem"/> from an <c>addBannerToLiveChatCommand</c> action.
    /// Returns null for other action types or when required fields are absent.
    /// </summary>
    public static Contracts.Models.BannerItem? ToBannerItem(
        this Action action,
        TimeProvider? timeProvider = null
    )
    {
        LiveChatBannerRenderer? banner = action
            .AddBannerToLiveChatCommand
            ?.BannerRenderer
            ?.LiveChatBannerRenderer;
        if (banner is null)
            return null;

        string? actionId = banner.ActionId;
        if (string.IsNullOrWhiteSpace(actionId))
            return null;

        // Extract "Pinned by @handle" from the banner header text runs
        string? pinnedBy = null;
        Message? headerText = banner.Header?.LiveChatBannerHeaderRenderer?.Text;
        if (headerText?.Runs is not null)
        {
            pinnedBy = string.Concat(
                    headerText.Runs.OfType<MessageText>().Select(r => r.Text ?? string.Empty)
                )
                .Trim();
            if (string.IsNullOrEmpty(pinnedBy))
                pinnedBy = null;
        }

        // ── Chat summary banner (LIVE_CHAT_BANNER_TYPE_CHAT_SUMMARY) ──
        LiveChatBannerChatSummaryRenderer? summaryRenderer = banner
            .Contents
            ?.LiveChatBannerChatSummaryRenderer;
        if (summaryRenderer is not null)
        {
            return new Contracts.Models.ChatSummaryBannerItem
            {
                ActionId = actionId!,
                BannerType = Contracts.Models.BannerType.ChatSummary,
                SummaryId = summaryRenderer.LiveChatSummaryId,
                Summary = summaryRenderer.ChatSummary?.Runs?.ToMessageParts() ?? [],
            };
        }

        // ── Call-for-questions (Q&A) banner ──────────────────────────────────
        LiveChatCallForQuestionsRenderer? qnaRenderer = banner
            .Contents
            ?.LiveChatCallForQuestionsRenderer;
        if (qnaRenderer is not null)
        {
            return new Contracts.Models.CallForQuestionsBannerItem
            {
                ActionId = actionId!,
                BannerType = Contracts.Models.BannerType.CallForQuestions,
                QuestionMessage = qnaRenderer.QuestionMessage?.Runs?.ToMessageParts() ?? [],
                CreatorHandle = qnaRenderer.CreatorAuthorName?.Text,
                CreatorAvatar = qnaRenderer.CreatorAvatar?.Thumbnails?.ToImage(
                    qnaRenderer.CreatorAuthorName?.Text
                ),
                FeatureLabel = qnaRenderer.FeatureLabel?.Text,
            };
        }

        // ── Redirect banner (LIVE_CHAT_BANNER_TYPE_CROSS_CHANNEL_REDIRECT) ──
        LiveChatBannerRedirectRenderer? redirectRenderer = banner
            .Contents
            ?.LiveChatBannerRedirectRenderer;
        if (redirectRenderer is not null)
        {
            // Extract the bold run as the redirect-target channel @handle.
            string? redirectHandle = null;
            if (redirectRenderer.BannerMessage?.Runs != null)
            {
                foreach (MessageRun run in redirectRenderer.BannerMessage.Runs)
                {
                    if (
                        run is MessageText { Bold: true } boldRun
                        && !string.IsNullOrEmpty(boldRun.Text)
                    )
                    {
                        redirectHandle = boldRun.Text;
                        break;
                    }
                }
            }

            // Null when the button is a "Learn more" link (urlEndpoint) rather than a "Go now" watchEndpoint.
            string? redirectVideoId = redirectRenderer
                .InlineActionButton
                ?.ButtonRenderer
                ?.Command
                ?.WatchEndpoint
                ?.VideoId;

            Contracts.Models.MessagePart[] redirectMessage =
                redirectRenderer.BannerMessage?.Runs?.ToMessageParts() ?? [];

            Contracts.Models.CrossChannelRedirectType redirectType = redirectVideoId is not null
                ? Contracts.Models.CrossChannelRedirectType.Redirect
                : Contracts.Models.CrossChannelRedirectType.Raid;

            return new Contracts.Models.CrossChannelRedirectBannerItem
            {
                ActionId = actionId!,
                BannerType = Contracts.Models.BannerType.CrossChannelRedirect,
                RedirectType = redirectType,
                RedirectChannelHandle = redirectHandle ?? string.Empty,
                RedirectVideoId = redirectVideoId,
                ChannelPhoto = redirectRenderer.AuthorPhoto?.Thumbnails?.ToImage(redirectHandle),
                BannerMessage = redirectMessage,
            };
        }

        // ── Pinned message banner ──────────────────────────────────────────────
        LiveChatTextMessageRenderer? textRenderer = banner.Contents?.LiveChatTextMessageRenderer;
        if (textRenderer is null)
            return null;

        Contracts.Models.Author author = new()
        {
            Name = textRenderer.AuthorName?.Text ?? "Unknown",
            ChannelId = textRenderer.AuthorExternalChannelId ?? string.Empty,
            Thumbnail = textRenderer.AuthorPhoto?.Thumbnails?.ToImage(
                textRenderer.AuthorName?.Text
            ),
        };

        bool isVerified = false;
        bool isModerator = false;
        bool isOwner = false;
        if (textRenderer.AuthorBadges != null)
        {
            foreach (AuthorBadgeContainer badgeContainer in textRenderer.AuthorBadges)
            {
                LiveChatAuthorBadgeRenderer? badge = badgeContainer.LiveChatAuthorBadgeRenderer;
                if (badge?.CustomThumbnail != null)
                {
                    author.Badge ??= new Contracts.Models.Badge
                    {
                        Thumbnail = badge.CustomThumbnail.Thumbnails?.ToImage(),
                        Label = badge.Tooltip
                            ?? badge.Accessibility?.AccessibilityData?.Label
                            ?? "Member",
                    };
                }
                else if (badge?.Icon?.IconType == "VERIFIED")
                {
                    isVerified = true;
                }
                else if (badge?.Icon?.IconType == "MODERATOR")
                {
                    isModerator = true;
                }
                else if (badge?.Icon?.IconType == "OWNER")
                {
                    isOwner = true;
                }
            }
        }

        Contracts.Models.MessagePart[] messageParts = textRenderer.Message?.Runs?.ToMessageParts()
            ?? [];

        DateTimeOffset timestamp = (timeProvider ?? TimeProvider.System).GetUtcNow();
        if (long.TryParse(textRenderer.TimestampUsec, out long tsUsec))
        {
            timestamp = DateTimeOffset.FromUnixTimeMilliseconds(tsUsec / 1000);
        }

        return new Contracts.Models.PinnedMessageBannerItem
        {
            ActionId = actionId!,
            BannerType = Contracts.Models.BannerType.PinnedMessage,
            PinnedBy = pinnedBy,
            Author = author,
            Message = messageParts,
            MessageId = textRenderer.Id ?? string.Empty,
            Timestamp = timestamp,
            IsVerified = isVerified,
            IsModerator = isModerator,
            IsOwner = isOwner,
        };
    }

    /// <summary>
    /// Extracts the target item ID and an optional replacement <see cref="Contracts.Models.ChatItem"/>
    /// from a <c>replaceChatItemAction</c>.
    /// Returns <c>(null, null)</c> for other action types or when required fields are absent.
    /// <c>Replacement</c> is null when the replacement renderer type produces no chat item
    /// (e.g. a placeholder renderer).
    /// </summary>
    public static (string? TargetItemId, Contracts.Models.ChatItem? Replacement) ToReplacedChatItem(
        this Action action,
        TimeProvider? timeProvider = null
    )
    {
        ReplaceChatItemAction? replace = action.ReplaceChatItemAction;
        string? targetId = replace?.TargetItemId;
        if (string.IsNullOrWhiteSpace(targetId))
            return (null, null);

        ReplacementItem? replacementItem = replace!.ReplacementItem;
        if (replacementItem is null)
            return (targetId!, null);

        // Synthesise an addChatItemAction so we can reuse ToChatItem.
        Action synth = new()
        {
            AddChatItemAction = new AddChatItemAction
            {
                Item = new AddChatItemActionItem
                {
                    LiveChatTextMessageRenderer = replacementItem.LiveChatTextMessageRenderer,
                    LiveChatPlaceholderItemRenderer =
                        replacementItem.LiveChatPlaceholderItemRenderer,
                },
            },
        };
        return (targetId!, synth.ToChatItem(timeProvider));
    }

    /// <summary>
    /// Returns the target action ID from a <c>removeBannerForLiveChatCommand</c>, or null.
    /// </summary>
    public static string? ToRemovedBannerActionId(this Action action) =>
        action.RemoveBannerForLiveChatCommand?.TargetActionId;

    /// <summary>
    /// Extracts a <see cref="Contracts.Models.EngagementItem"/> from a
    /// <c>liveChatViewerEngagementMessageRenderer</c> inside an <c>addChatItemAction</c>.
    /// Returns null for other action types or when required fields are absent.
    /// </summary>
    public static Contracts.Models.EngagementItem? ToEngagementItem(
        this Action action,
        TimeProvider? timeProvider = null
    )
    {
        Models.Response.LiveChatViewerEngagementMessageRenderer? renderer = action
            .AddChatItemAction
            ?.Item
            ?.LiveChatViewerEngagementMessageRenderer;
        if (renderer is null)
            return null;

        string? id = renderer.Id;
        if (string.IsNullOrWhiteSpace(id))
            return null;

        DateTimeOffset timestamp = (timeProvider ?? TimeProvider.System).GetUtcNow();
        if (long.TryParse(renderer.TimestampUsec, out long usec))
            timestamp = DateTimeOffset.FromUnixTimeMilliseconds(usec / 1000);

        string? iconType = renderer.Icon?.IconType;
        string? learnMoreUrl = renderer
            .ActionButton
            ?.ButtonRenderer
            ?.NavigationEndpoint
            ?.UrlEndpoint
            ?.Url;

        Contracts.Models.EngagementMessageType msgType = iconType switch
        {
            "POLL" => Contracts.Models.EngagementMessageType.PollResult,
            "YOUTUBE_ROUND" when learnMoreUrl?.Contains("subs_only_chat_viewer") == true =>
                Contracts.Models.EngagementMessageType.SubscribersOnly,
            "YOUTUBE_ROUND" when learnMoreUrl?.Contains("2853856") == true => Contracts
                .Models
                .EngagementMessageType
                .CommunityGuidelines,
            _ => Contracts.Models.EngagementMessageType.Unknown,
        };

        return new Contracts.Models.EngagementItem
        {
            Id = id!,
            Timestamp = timestamp,
            MessageType = msgType,
            Message = renderer.Message?.Runs?.ToMessageParts() ?? [],
            LearnMoreUrl = learnMoreUrl,
        };
    }

    /// <summary>
    /// Parses a vote-count run string like "1,234 votes" or "0 votes" into an integer.
    /// Returns null if the text is absent or unparseable.
    /// </summary>
    private static int? ParseVoteCount(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        // Take the token before the first space ("1,234 votes" → "1,234")
        string trimmed = text!.Trim();
        int spaceIdx = trimmed.IndexOf(' ');
        string numPart = spaceIdx > 0 ? trimmed.Substring(0, spaceIdx) : trimmed;

        // Strip thousands separators and parse
        string digits = numPart.Replace(",", string.Empty);
        return int.TryParse(digits, out int n) ? n : null;
    }

    #region Regex Definitions
#if NET7_0_OR_GREATER
    [GeneratedRegex(
        "<link[^>]*rel=\"canonical\"[^>]*href=\"[^\"]*watch\\?v=([A-Za-z0-9_-]{11})[^\"]*\"",
        RegexOptions.Compiled
    )]
    private static partial Regex LiveIdRegex();

    [GeneratedRegex("\"externalChannelId\":\\s*\"(UC[A-Za-z0-9_-]{22})\"", RegexOptions.Compiled)]
    private static partial Regex ExternalChannelIdRegex();

    [GeneratedRegex(
        "\"videoOwnerRenderer\":.*?\"browseId\":\\s*\"(UC[A-Za-z0-9_-]{22})\"",
        RegexOptions.Compiled | RegexOptions.Singleline
    )]
    private static partial Regex VideoOwnerRegex();

    [GeneratedRegex("\"isReplay\":\\s*(true)", RegexOptions.Compiled)]
    private static partial Regex ReplayRegex();

    [GeneratedRegex("\"INNERTUBE_API_KEY\":\\s*\"([^\"]*)\"", RegexOptions.Compiled)]
    private static partial Regex ApiKeyRegex();

    [GeneratedRegex("\"INNERTUBE_CONTEXT_CLIENT_VERSION\":\\s*\"([^\"]*)\"", RegexOptions.Compiled)]
    private static partial Regex ClientVersionRegex();

    [GeneratedRegex("\"continuation\":\\s*\"([^\"]*)\"", RegexOptions.Compiled)]
    private static partial Regex ContinuationRegex();

    [GeneratedRegex("\"isLiveNow\":\\s*(true|false)", RegexOptions.Compiled)]
    private static partial Regex IsLiveNowRegex();

    [GeneratedRegex(@"^(\d{1,3}(?:[.,'\u00a0\u202f ]\d{3})+|\d+)(?=$|\s)")]
    private static partial Regex LeadingWholeNumberRegex();

    [GeneratedRegex(@"^([\d.,]+)\s*([KMB])?\s+(?:subscribers?|videos?)$")]
    private static partial Regex EnglishCountRegex();

    [GeneratedRegex("\"isUpcoming\":\\s*(true|false)", RegexOptions.Compiled)]
    private static partial Regex IsUpcomingRegex();

    [GeneratedRegex("\"isLive\":\\s*(true|false)", RegexOptions.Compiled)]
    private static partial Regex IsLiveRegex();

    [GeneratedRegex("\"videoId\":\"([A-Za-z0-9_-]{11})\"", RegexOptions.Compiled)]
    private static partial Regex StreamsVideoIdRegex();

    [GeneratedRegex(
        "\"thumbnailOverlayTimeStatusRenderer\":\\{[\\s\\S]*?\"style\":\"(LIVE|UPCOMING|DEFAULT)\"",
        RegexOptions.Compiled
    )]
    private static partial Regex StreamsOverlayStyleRegex();

    [GeneratedRegex("\"upcomingEventData\":\\{\"startTime\":\"(\\d+)\"", RegexOptions.Compiled)]
    private static partial Regex StreamsUpcomingStartTimeRegex();

    [GeneratedRegex("\"shortViewCountText\":\\{\"simpleText\":\"([^\"]+)\"", RegexOptions.Compiled)]
    private static partial Regex StreamsShortViewCountSimpleTextRegex();

    [GeneratedRegex("\"viewCountText\":\\{\"simpleText\":\"([^\"]+)\"", RegexOptions.Compiled)]
    private static partial Regex StreamsViewCountSimpleTextRegex();

    [GeneratedRegex(
        "\"shortViewCountText\":\\{\"runs\":\\[\\{\"text\":\"([^\"]+)\"",
        RegexOptions.Compiled
    )]
    private static partial Regex StreamsShortViewCountRunRegex();

    [GeneratedRegex(@"member for (\d+) months?", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex MilestoneMonthsRegex();

    [GeneratedRegex(
        @"Gifted (\d+|a) .*? membership",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    )] // Handle "a membership"
    private static partial Regex GiftedCountRegex();

    [GeneratedRegex(
        @"^Sent (\d+) .*? gift memberships?$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    )] // Match start, handle optional 's'
    private static partial Regex GiftedSentCountRegex();

    [GeneratedRegex(
        @"Welcome to (.*?) membership",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    )]
    private static partial Regex NewMemberLevelRegex();

    [GeneratedRegex(@"^Welcome to (.+)!$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex NewMemberLevelFromSubtextRegex();

    [GeneratedRegex(
        @"^Upgraded membership to (.+)!$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    )]
    private static partial Regex UpgradedMemberLevelFromSubtextRegex();

    // Regex to extract gifter name from redemption message like "GifterName gifted you..."
    [GeneratedRegex(@"^(.*?) gifted you", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex GiftRedemptionGifterRegex();

    // Regex to extract gift item name and Jewel amount from "sent {item} for {n} Jewels"
    [GeneratedRegex(
        @"^sent (.+) for (\d+) Jewels?$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    )]
    private static partial Regex JewelsGiftTextRegex();
#else
    // Fallback for .NET Standard 2.1
    private static readonly Regex _liveIdRegex = new(
        "<link[^>]*rel=\"canonical\"[^>]*href=\"[^\"]*watch\\?v=([A-Za-z0-9_-]{11})[^\"]*\"",
        RegexOptions.Compiled
    );

    private static Regex LiveIdRegex() => _liveIdRegex;

    private static readonly Regex _externalChannelIdRegex = new(
        "\"externalChannelId\":\\s*\"(UC[A-Za-z0-9_-]{22})\"",
        RegexOptions.Compiled
    );

    private static Regex ExternalChannelIdRegex() => _externalChannelIdRegex;

    private static readonly Regex _videoOwnerRegex = new(
        "\"videoOwnerRenderer\":.*?\"browseId\":\\s*\"(UC[A-Za-z0-9_-]{22})\"",
        RegexOptions.Compiled | RegexOptions.Singleline
    );

    private static Regex VideoOwnerRegex() => _videoOwnerRegex;

    private static readonly Regex _replayRegex = new(
        "\"isReplay\":\\s*(true)",
        RegexOptions.Compiled
    );

    private static Regex ReplayRegex() => _replayRegex;

    private static readonly Regex _apiKeyRegex = new(
        "\"INNERTUBE_API_KEY\":\\s*\"([^\"]*)\"",
        RegexOptions.Compiled
    );

    private static Regex ApiKeyRegex() => _apiKeyRegex;

    private static readonly Regex _clientVersionRegex = new(
        "\"INNERTUBE_CONTEXT_CLIENT_VERSION\":\\s*\"([^\"]*)\"",
        RegexOptions.Compiled
    );

    private static Regex ClientVersionRegex() => _clientVersionRegex;

    private static readonly Regex _continuationRegex = new(
        "\"continuation\":\\s*\"([^\"]*)\"",
        RegexOptions.Compiled
    );

    private static Regex ContinuationRegex() => _continuationRegex;

    private static readonly Regex _isLiveNowRegex = new(
        "\"isLiveNow\":\\s*(true|false)",
        RegexOptions.Compiled
    );

    private static Regex IsLiveNowRegex() => _isLiveNowRegex;

    private static readonly Regex _isUpcomingRegex = new(
        "\"isUpcoming\":\\s*(true|false)",
        RegexOptions.Compiled
    );

    private static Regex IsUpcomingRegex() => _isUpcomingRegex;

    private static readonly Regex _leadingWholeNumberRegex = new(
        @"^(\d{1,3}(?:[.,'\u00a0\u202f ]\d{3})+|\d+)(?=$|\s)",
        RegexOptions.Compiled
    );

    private static Regex LeadingWholeNumberRegex() => _leadingWholeNumberRegex;

    private static readonly Regex _englishCountRegex = new(
        @"^([\d.,]+)\s*([KMB])?\s+(?:subscribers?|videos?)$",
        RegexOptions.Compiled
    );

    private static Regex EnglishCountRegex() => _englishCountRegex;

    private static readonly Regex _isLiveRegex = new(
        "\"isLive\":\\s*(true|false)",
        RegexOptions.Compiled
    );

    private static Regex IsLiveRegex() => _isLiveRegex;

    private static readonly Regex _streamsVideoIdRegex = new(
        "\"videoId\":\"([A-Za-z0-9_-]{11})\"",
        RegexOptions.Compiled
    );

    private static Regex StreamsVideoIdRegex() => _streamsVideoIdRegex;

    private static readonly Regex _streamsOverlayStyleRegex = new(
        "\"thumbnailOverlayTimeStatusRenderer\":\\{[\\s\\S]*?\"style\":\"(LIVE|UPCOMING|DEFAULT)\"",
        RegexOptions.Compiled
    );

    private static Regex StreamsOverlayStyleRegex() => _streamsOverlayStyleRegex;

    private static readonly Regex _streamsUpcomingStartTimeRegex = new(
        "\"upcomingEventData\":\\{\"startTime\":\"(\\d+)\"",
        RegexOptions.Compiled
    );

    private static Regex StreamsUpcomingStartTimeRegex() => _streamsUpcomingStartTimeRegex;

    private static readonly Regex _streamsShortViewCountSimpleTextRegex = new(
        "\"shortViewCountText\":\\{\"simpleText\":\"([^\"]+)\"",
        RegexOptions.Compiled
    );

    private static Regex StreamsShortViewCountSimpleTextRegex() =>
        _streamsShortViewCountSimpleTextRegex;

    private static readonly Regex _streamsViewCountSimpleTextRegex = new(
        "\"viewCountText\":\\{\"simpleText\":\"([^\"]+)\"",
        RegexOptions.Compiled
    );

    private static Regex StreamsViewCountSimpleTextRegex() => _streamsViewCountSimpleTextRegex;

    private static readonly Regex _streamsShortViewCountRunRegex = new(
        "\"shortViewCountText\":\\{\"runs\":\\[\\{\"text\":\"([^\"]+)\"",
        RegexOptions.Compiled
    );

    private static Regex StreamsShortViewCountRunRegex() => _streamsShortViewCountRunRegex;

    private static readonly Regex _milestoneMonthsRegex = new(
        @"member for (\d+) months?",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    private static Regex MilestoneMonthsRegex() => _milestoneMonthsRegex;

    private static readonly Regex _giftedCountRegex = new(
        @"Gifted (\d+|a) .*? membership",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    private static Regex GiftedCountRegex() => _giftedCountRegex;

    private static readonly Regex _giftedSentCountRegex = new(
        @"^Sent (\d+) .*? gift memberships?$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    private static Regex GiftedSentCountRegex() => _giftedSentCountRegex;

    private static readonly Regex _newMemberLevelRegex = new(
        @"Welcome to (.*?) membership",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    private static Regex NewMemberLevelRegex() => _newMemberLevelRegex;

    private static readonly Regex _newMemberLevelFromSubtextRegex = new(
        @"^Welcome to (.+)!$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    private static Regex NewMemberLevelFromSubtextRegex() => _newMemberLevelFromSubtextRegex;

    private static readonly Regex _upgradedMemberLevelFromSubtextRegex = new(
        @"^Upgraded membership to (.+)!$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    private static Regex UpgradedMemberLevelFromSubtextRegex() =>
        _upgradedMemberLevelFromSubtextRegex;

    private static readonly Regex _giftRedemptionGifterRegex = new(
        @"^(.*?) gifted you",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    private static Regex GiftRedemptionGifterRegex() => _giftRedemptionGifterRegex;

    private static readonly Regex _jewelsGiftTextRegex = new(
        @"^sent (.+) for (\d+) Jewels?$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    private static Regex JewelsGiftTextRegex() => _jewelsGiftTextRegex;
#endif

    #endregion

    // Helper extension method to convert message parts back to a simple string
    internal static string ToSimpleString(this IEnumerable<Contracts.Models.MessagePart>? parts) // Use contract type
    {
        return string.Join(
            "",
            parts?.Select(p =>
                p switch
                {
                    Contracts.Models.TextPart tp => tp.Text,
                    Contracts.Models.EmojiPart ep => ep.EmojiText,
                    Contracts.Models.ImagePart ip => ip.Alt,
                    _ => "",
                }
            ) ?? []
        );
    }

    /// <summary>
    /// Extracts a <see cref="Contracts.Models.GiftItem"/> from a <c>giftMessageViewModel</c>
    /// nested inside an <c>addChatItemAction</c>.
    /// Returns null for other action types or when required fields are absent.
    /// </summary>
    public static Contracts.Models.GiftItem? ToGiftItem(this Action action)
    {
        Models.Response.GiftMessageViewModel? vm = action
            .AddChatItemAction
            ?.Item
            ?.GiftMessageViewModel;
        if (vm is null)
            return null;

        string? id = vm.Id;
        if (string.IsNullOrWhiteSpace(id))
            return null;

        string authorHandle = vm.AuthorName?.Content?.Trim() ?? string.Empty;
        string text = vm.Text?.Content ?? string.Empty;

        string? giftItemName = null;
        int? jewelAmount = null;
        int? comboCount = null;
        Match giftMatch = JewelsGiftTextRegex().Match(text);
        if (giftMatch.Success)
        {
            giftItemName = giftMatch.Groups[1].Value;
            if (int.TryParse(giftMatch.Groups[2].Value, out int parsed))
                jewelAmount = parsed;
        }
        else if (ReadJewelsCombo(text) is { } combo)
        {
            (comboCount, giftItemName, jewelAmount) = combo;
        }
        else if (text.StartsWith(SentPrefix, StringComparison.Ordinal))
        {
            giftItemName = text.Substring(SentPrefix.Length).Trim();
        }

        // The image description names the gift the same way for every gift: "@handle sent a gift, Heart".
        string? labelled = vm.GiftImageA11yLabel;
        int labelAt = labelled?.LastIndexOf(SentAGiftMarker, StringComparison.Ordinal) ?? -1;
        if (labelAt >= 0)
        {
            giftItemName = labelled!.Substring(labelAt + SentAGiftMarker.Length).Trim();
        }

        Models.Response.ViewModelClientResource? resource = vm
            .Image?.Sources?.FirstOrDefault()
            ?.ClientResource;

        return new Contracts.Models.GiftItem
        {
            Id = id!,
            AuthorHandle = authorHandle,
            AuthorAvatar = vm.AuthorAvatar?.AvatarViewModel?.Image?.Sources?.ToImage(),
            Text = text,
            GiftItemName = giftItemName,
            JewelAmount = jewelAmount,
            GiftImageName = resource?.ImageName,
            GiftImageColor = resource?.ImageColor?.ToHex6Color(),
            GiftImage = vm.GiftImage?.Sources?.ToImage(),
            GiftKey = GiftKeyFromImage(vm.GiftImage?.Sources?.FirstOrDefault()?.Url),
            ComboCount = comboCount,
        };
    }

    private const string SentPrefix = "sent ";
    private const string SentAGiftMarker = " sent a gift, ";

    // "comboed x3 Yes for 6 Jewels": the same gift sent several times in a row, for the Jewels of all of them.
    private static (int Count, string Name, int Jewels)? ReadJewelsCombo(string text)
    {
        const string prefix = "comboed x";
        const string jewelsMarker = " for ";
        if (!text.StartsWith(prefix, StringComparison.Ordinal))
        {
            return null;
        }

        int countEnd = text.IndexOf(' ', prefix.Length);
        int jewelsAt = text.LastIndexOf(jewelsMarker, StringComparison.Ordinal);
        if (countEnd < 0 || jewelsAt <= countEnd)
        {
            return null;
        }

        string jewelsText = text.Substring(jewelsAt + jewelsMarker.Length);
        int jewelsEnd = jewelsText.IndexOf(' ');
        return
            int.TryParse(
                text.Substring(prefix.Length, countEnd - prefix.Length),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out int count
            )
            && jewelsEnd > 0
            && int.TryParse(
                jewelsText.Substring(0, jewelsEnd),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out int jewels
            )
            ? (count, text.Substring(countEnd + 1, jewelsAt - countEnd - 1).Trim(), jewels)
            : null;
    }

    // ".../pdg/gift/assets/sparkles_v2_320x320.png=w480-h480" -> "sparkles"; "gold_coin.png" -> "gold_coin".
    // The file names the gift in every interface language; its displayed name is translated.
    internal static string? GiftKeyFromImage(string? url)
    {
        const string marker = "/gift/assets/";
        int at = url?.IndexOf(marker, StringComparison.Ordinal) ?? -1;
        if (at < 0)
        {
            return null;
        }

        string file = url!.Substring(at + marker.Length);
        int end = file.IndexOfAny(['.', '=', '?']);
        string name = end < 0 ? file : file.Substring(0, end);
        string[] parts = name.Split('_');
        int keep = parts.Length;
        while (keep > 1 && IsVariantSuffix(parts[keep - 1]))
        {
            keep--;
        }

        return string.Join("_", parts, 0, keep);
    }

    // "v2" (asset revision) or "320x320" (size) at the end of an asset file name.
    private static bool IsVariantSuffix(string part) =>
        (part.Length > 1 && part[0] == 'v' && part.Skip(1).All(char.IsDigit))
        || (
            part.Contains('x')
            && part.Split('x').All(static p => p.Length > 0 && p.All(char.IsDigit))
        );

    /// <summary>
    /// The entity updates of a chat response, from <c>frameworkUpdates</c> at the top and inside the continuation.
    /// </summary>
    public static List<Contracts.Models.EntityMutation> ExtractEntityMutations(
        LiveChatResponse? response
    )
    {
        List<Contracts.Models.EntityMutation> result = [];
        foreach (
            FrameworkUpdates? updates in new[]
            {
                response?.FrameworkUpdates,
                response?.ContinuationContents?.FrameworkUpdates,
            }
        )
        {
            foreach (Mutation mutation in updates?.EntityBatchUpdate?.Mutations ?? [])
            {
                if (string.IsNullOrEmpty(mutation.EntityKey))
                {
                    continue;
                }

                bool isDelete = string.Equals(
                    mutation.Type,
                    "ENTITY_MUTATION_TYPE_DELETE",
                    StringComparison.Ordinal
                );
                KeyValuePair<string, JsonElement> payload =
                    mutation.Payload?.ExtensionData?.FirstOrDefault() ?? default;
                if (payload.Key is null && !isDelete)
                {
                    continue;
                }

                result.Add(
                    new Contracts.Models.EntityMutation
                    {
                        EntityKey = mutation.EntityKey!,
                        PayloadType = payload.Key ?? string.Empty,
                        IsDelete = isDelete,
                        Payload = payload.Key is null ? default : payload.Value.Clone(),
                    }
                );
            }
        }

        return result;
    }

    /// <summary>
    /// The creator goal in a <c>creatorGoalEntity</c> update. Observed 2026-11-17 over full goal lifetimes: goalId,
    /// creatorGoalState (CREATOR_GOAL_STATE_ACTIVE, then CREATOR_GOAL_STATE_COMPLETE when reached or
    /// CREATOR_GOAL_STATE_NOT_ACHIEVED when the timer ran out), currentGoalCount and totalGoalCount as
    /// strings, endTimestampMs, goalDescription.content, goalTargetText.content and isXpGoal.
    /// </summary>
    public static Contracts.Models.CreatorGoalItem? ToCreatorGoal(
        Contracts.Models.EntityMutation mutation
    )
    {
        if (
            mutation.IsDelete
            || mutation.PayloadType != "creatorGoalEntity"
            || mutation.Payload.ValueKind != JsonValueKind.Object
        )
        {
            return null;
        }

        JsonElement goal = mutation.Payload;
        string? rawState = ReadString(goal, "creatorGoalState");
        return new Contracts.Models.CreatorGoalItem
        {
            GoalId = ReadString(goal, "goalId") ?? mutation.EntityKey,
            EntityKey = mutation.EntityKey,
            RawState = rawState,
            State = rawState switch
            {
                "CREATOR_GOAL_STATE_ACTIVE" => Contracts.Models.CreatorGoalState.Active,
                "CREATOR_GOAL_STATE_COMPLETE" or "CREATOR_GOAL_STATE_ACHIEVED" => Contracts
                    .Models
                    .CreatorGoalState
                    .Achieved,
                "CREATOR_GOAL_STATE_NOT_ACHIEVED" => Contracts.Models.CreatorGoalState.NotAchieved,
                _ => Contracts.Models.CreatorGoalState.Unknown,
            },
            CurrentCount = ReadInt64(goal, "currentGoalCount") ?? 0,
            TargetCount = ReadInt64(goal, "totalGoalCount") ?? 0,
            EndsAt = ReadInt64(goal, "endTimestampMs") is { } endMs
                ? DateTimeOffset.FromUnixTimeMilliseconds(endMs)
                : null,
            Description = ReadContent(goal, "goalDescription"),
            TargetText = ReadContent(goal, "goalTargetText"),
            IsXpGoal =
                goal.TryGetProperty("isXpGoal", out JsonElement xp)
                && xp.ValueKind == JsonValueKind.True,
        };
    }

    /// <summary>
    /// The reactions in an <c>emojiFountainDataEntity</c> update: reactionBuckets of totalReactions,
    /// duration.seconds and intensityScore, and updateTimeUsec.
    /// </summary>
    public static Contracts.Models.ReactionsItem? ToReactions(
        Contracts.Models.EntityMutation mutation
    )
    {
        if (
            mutation.IsDelete
            || mutation.PayloadType != "emojiFountainDataEntity"
            || mutation.Payload.ValueKind != JsonValueKind.Object
            || !mutation.Payload.TryGetProperty("reactionBuckets", out JsonElement buckets)
            || buckets.ValueKind != JsonValueKind.Array
        )
        {
            return null;
        }

        List<Contracts.Models.ReactionBucket> result = [];
        foreach (JsonElement bucket in buckets.EnumerateArray())
        {
            long seconds = bucket.TryGetProperty("duration", out JsonElement duration)
                ? ReadInt64(duration, "seconds") ?? 0
                : 0;
            result.Add(
                new Contracts.Models.ReactionBucket
                {
                    TotalReactions = ReadInt64(bucket, "totalReactions") ?? 0,
                    Duration = TimeSpan.FromSeconds(seconds),
                    IntensityScore = (int)(ReadInt64(bucket, "intensityScore") ?? 0),
                }
            );
        }

        return new Contracts.Models.ReactionsItem
        {
            EntityKey = mutation.EntityKey,
            UpdatedAt = ReadInt64(mutation.Payload, "updateTimeUsec") is { } usec
                ? DateTimeOffset.FromUnixTimeMilliseconds(usec / 1000)
                : null,
            Buckets = result,
        };
    }

    /// <summary>
    /// Reads an <c>updated_metadata</c> response. Observed 2026-11-17: updateViewershipAction
    /// (videoViewCountRenderer.isLive and originalViewCount; isEmpty once ended), updateDateTextAction,
    /// updateTitleAction, updateDescriptionAction, and likeCountEntity (likeCountIfIndifferentNumber) in
    /// frameworkUpdates; the next request is due after continuation.timedContinuationData.timeoutMs (5 s live,
    /// 30 s waiting, 60 s ended).
    /// </summary>
    public static (
        Contracts.Models.StreamMetadataItem Metadata,
        string? Continuation,
        int TimeoutMs
    ) ParseUpdatedMetadata(string json, string liveId)
    {
        Contracts.Models.StreamMetadataItem metadata = new() { LiveId = liveId };
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;
        if (
            root.TryGetProperty("actions", out JsonElement actions)
            && actions.ValueKind == JsonValueKind.Array
        )
        {
            foreach (JsonElement action in actions.EnumerateArray())
            {
                if (
                    action.TryGetProperty("updateViewershipAction", out JsonElement viewership)
                    && viewership.TryGetProperty("viewCount", out JsonElement viewCount)
                    && viewCount.TryGetProperty("videoViewCountRenderer", out JsonElement renderer)
                )
                {
                    bool isLive =
                        renderer.TryGetProperty("isLive", out JsonElement live)
                        && live.ValueKind == JsonValueKind.True;
                    metadata.IsLive = isLive;
                    long? count = ReadInt64(renderer, "originalViewCount");
                    if (isLive)
                    {
                        metadata.ViewerCount = count;
                    }
                    else
                    {
                        metadata.ViewCount = count;
                    }
                }
                else if (action.TryGetProperty("updateDateTextAction", out JsonElement date))
                {
                    metadata.DateText = PlainText(date, "dateText");
                }
                else if (action.TryGetProperty("updateTitleAction", out JsonElement title))
                {
                    metadata.Title = PlainText(title, "title");
                }
                else if (
                    action.TryGetProperty("updateDescriptionAction", out JsonElement description)
                )
                {
                    metadata.Description = PlainText(description, "description");
                }
            }
        }

        if (
            root.TryGetProperty("frameworkUpdates", out JsonElement updates)
            && updates.TryGetProperty("entityBatchUpdate", out JsonElement batch)
            && batch.TryGetProperty("mutations", out JsonElement mutations)
            && mutations.ValueKind == JsonValueKind.Array
        )
        {
            foreach (JsonElement mutation in mutations.EnumerateArray())
            {
                if (
                    mutation.TryGetProperty("payload", out JsonElement payload)
                    && payload.TryGetProperty("likeCountEntity", out JsonElement likes)
                )
                {
                    metadata.LikeCount = ReadInt64(likes, "likeCountIfIndifferentNumber");
                }
            }
        }

        string? continuation = null;
        int timeoutMs = 0;
        if (
            root.TryGetProperty("continuation", out JsonElement next)
            && next.TryGetProperty("timedContinuationData", out JsonElement timed)
        )
        {
            continuation = ReadString(timed, "continuation");
            timeoutMs = (int)(ReadInt64(timed, "timeoutMs") ?? 0);
        }

        return (metadata, continuation, timeoutMs);
    }

    /// <summary>
    /// The chat replay continuation of a past stream's watch page
    /// (<c>conversationBar.liveChatRenderer.continuations[0]</c>, with <c>isReplay</c>); null when the page has no
    /// replay (chat was off, or the stream is still live). Only this token opens the replay page; the view selector's
    /// tokens on the watch page are refused. The options carry the page's API key and client version.
    /// </summary>
    public static FetchOptions? GetReplayOptions(string watchPageHtml)
    {
        Match key = ApiKeyRegex().Match(watchPageHtml);
        Match version = ClientVersionRegex().Match(watchPageHtml);
        string? liveId = TryExtractLiveId(watchPageHtml);
        if (!key.Success || !version.Success || liveId is null)
        {
            return null;
        }

        string? json = ExtractJsonObjectAfterMarker(watchPageHtml, "ytInitialData");
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        using JsonDocument document = JsonDocument.Parse(json!);
        if (
            !document.RootElement.TryGetProperty("contents", out JsonElement contents)
            || !contents.TryGetProperty("twoColumnWatchNextResults", out JsonElement results)
            || !results.TryGetProperty("conversationBar", out JsonElement bar)
            || !bar.TryGetProperty("liveChatRenderer", out JsonElement chat)
            || !(
                chat.TryGetProperty("isReplay", out JsonElement replay)
                && replay.ValueKind == JsonValueKind.True
            )
            || !chat.TryGetProperty("continuations", out JsonElement continuations)
            || continuations.ValueKind != JsonValueKind.Array
            || continuations.GetArrayLength() == 0
            || !continuations[0].TryGetProperty("reloadContinuationData", out JsonElement reload)
        )
        {
            return null;
        }

        return ReadString(reload, "continuation") is { } continuation
            ? new FetchOptions
            {
                ApiKey = key.Groups[1].Value,
                ClientVersion = version.Groups[1].Value,
                Continuation = continuation,
                LiveId = liveId,
            }
            : null;
    }

    /// <summary>The chat replay page's data (<c>window["ytInitialData"]</c>), in the shape of a chat response.</summary>
    public static LiveChatResponse? ParseReplayPage(string html)
    {
        string? json = ExtractJsonObjectAfterMarker(html, "ytInitialData");
        return string.IsNullOrWhiteSpace(json)
            ? null
            : JsonSerializer.Deserialize(
                json!,
                YTLiveChatJsonSerializerContext.Default.LiveChatResponse
            );
    }

    /// <summary>
    /// Reads a channel page fetched in English. Observed 2026-11-17: metadata.channelMetadataRenderer (externalId,
    /// title, description, keywords, vanityChannelUrl) and header.pageHeaderRenderer.content.pageHeaderViewModel
    /// (metadata rows: the handle, then "1.16M subscribers" and "1,259 videos"; avatar and banner sources; the
    /// title's attachment badge; the attribution link).
    /// </summary>
    public static Contracts.Models.ChannelInfo? ParseChannelPage(string html)
    {
        string? json = ExtractJsonObjectAfterMarker(html, "ytInitialData");
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        using JsonDocument document = JsonDocument.Parse(json!);
        JsonElement root = document.RootElement;
        if (
            !root.TryGetProperty("metadata", out JsonElement metadata)
            || !metadata.TryGetProperty("channelMetadataRenderer", out JsonElement channel)
            || ReadString(channel, "externalId") is not { } channelId
        )
        {
            return null;
        }

        Contracts.Models.ChannelInfo info = new()
        {
            ChannelId = channelId,
            Title = ReadString(channel, "title") ?? string.Empty,
            Description = ReadString(channel, "description"),
            Keywords = ReadString(channel, "keywords"),
            Handle =
                ReadString(channel, "vanityChannelUrl") is { } vanity
                && vanity.LastIndexOf('/') is int slash and >= 0
                    ? vanity.Substring(slash + 1)
                    : null,
        };

        if (
            root.TryGetProperty("header", out JsonElement header)
            && header.TryGetProperty("pageHeaderRenderer", out JsonElement pageHeader)
            && pageHeader.TryGetProperty("content", out JsonElement content)
            && content.TryGetProperty("pageHeaderViewModel", out JsonElement view)
        )
        {
            foreach (string part in MetadataParts(view))
            {
                if (part.StartsWith("@", StringComparison.Ordinal))
                {
                    info.Handle ??= part;
                }
                else if (
                    part.EndsWith("subscribers", StringComparison.Ordinal)
                    || part.EndsWith("subscriber", StringComparison.Ordinal)
                )
                {
                    info.SubscriberCountText = part;
                    info.SubscriberCount = AbbreviatedCount(part);
                }
                else if (
                    part.EndsWith("videos", StringComparison.Ordinal)
                    || part.EndsWith("video", StringComparison.Ordinal)
                )
                {
                    info.VideoCount = AbbreviatedCount(part);
                }
            }

            info.AvatarUrl = LargestSource(
                view,
                "image",
                "decoratedAvatarViewModel",
                "avatar",
                "avatarViewModel",
                "image"
            );
            info.BannerUrl = LargestSource(view, "banner", "imageBannerViewModel", "image");
            string badges = view.TryGetProperty("title", out JsonElement title)
                ? title.GetRawText()
                : string.Empty;
            info.IsVerified = badges.Contains("CHECK_CIRCLE_FILLED", StringComparison.Ordinal);
            info.IsOfficialArtist = badges.Contains("AUDIO_BADGE", StringComparison.Ordinal);
            if (
                view.TryGetProperty("attribution", out JsonElement attribution)
                && attribution.TryGetProperty(
                    "attributionViewModel",
                    out JsonElement attributionView
                )
                && attributionView.TryGetProperty("text", out JsonElement attributionText)
            )
            {
                info.Link = ReadString(attributionText, "content");
            }
        }

        return info;
    }

    private static IEnumerable<string> MetadataParts(JsonElement view)
    {
        if (
            !view.TryGetProperty("metadata", out JsonElement metadata)
            || !metadata.TryGetProperty("contentMetadataViewModel", out JsonElement content)
            || !content.TryGetProperty("metadataRows", out JsonElement rows)
            || rows.ValueKind != JsonValueKind.Array
        )
        {
            yield break;
        }

        foreach (JsonElement row in rows.EnumerateArray())
        {
            if (
                !row.TryGetProperty("metadataParts", out JsonElement parts)
                || parts.ValueKind != JsonValueKind.Array
            )
            {
                continue;
            }

            foreach (JsonElement part in parts.EnumerateArray())
            {
                if (
                    part.TryGetProperty("text", out JsonElement text)
                    && ReadString(text, "content") is { Length: > 0 } value
                )
                {
                    yield return value;
                }
            }
        }
    }

    // English counts as YouTube abbreviates them: "1.16M subscribers", "523K subscribers", "1,259 videos", "1 video".
    private static long? AbbreviatedCount(string text)
    {
        Match match = EnglishCountRegex().Match(text);
        if (
            !match.Success
            || !decimal.TryParse(
                match.Groups[1].Value.Replace(",", string.Empty),
                System.Globalization.NumberStyles.AllowDecimalPoint,
                System.Globalization.CultureInfo.InvariantCulture,
                out decimal number
            )
        )
        {
            return null;
        }

        decimal factor = match.Groups[2].Value switch
        {
            "K" => 1_000m,
            "M" => 1_000_000m,
            "B" => 1_000_000_000m,
            _ => 1m,
        };
        return (long)Math.Round(number * factor);
    }

    private static string? LargestSource(JsonElement element, params string[] path)
    {
        JsonElement current = element;
        foreach (string step in path)
        {
            if (!current.TryGetProperty(step, out current))
            {
                return null;
            }
        }

        if (
            !current.TryGetProperty("sources", out JsonElement sources)
            || sources.ValueKind != JsonValueKind.Array
        )
        {
            return null;
        }

        string? best = null;
        long bestWidth = -1;
        foreach (JsonElement source in sources.EnumerateArray())
        {
            long width = ReadInt64(source, "width") ?? 0;
            if (ReadString(source, "url") is { } url && width >= bestWidth)
            {
                best = url;
                bestWidth = width;
            }
        }

        return best;
    }

    // A text node as plain text: simpleText, or the runs joined.
    private static string? PlainText(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out JsonElement text))
        {
            return null;
        }

        if (ReadString(text, "simpleText") is { } simple)
        {
            return simple;
        }

        if (
            !text.TryGetProperty("runs", out JsonElement runs)
            || runs.ValueKind != JsonValueKind.Array
        )
        {
            return null;
        }

        System.Text.StringBuilder builder = new();
        foreach (JsonElement run in runs.EnumerateArray())
        {
            _ = builder.Append(ReadString(run, "text"));
        }

        return builder.ToString();
    }

    /// <summary>
    /// The reply count in a <c>replyCountEntity</c> update. Observed 2026-11-17: replyCountNumber as a string, beside
    /// a localized replyCount text.
    /// </summary>
    public static Contracts.Models.ReplyCountItem? ToReplyCount(
        Contracts.Models.EntityMutation mutation
    ) =>
        mutation.IsDelete
        || mutation.PayloadType != "replyCountEntity"
        || mutation.Payload.ValueKind != JsonValueKind.Object
            ? null
            : new Contracts.Models.ReplyCountItem
            {
                EntityKey = mutation.EntityKey,
                Count = ReadInt64(mutation.Payload, "replyCountNumber") ?? 0,
            };

    private static string? ReadString(JsonElement element, string name) =>
        element.TryGetProperty(name, out JsonElement value)
        && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    // Innertube writes 64-bit numbers as strings and small ones as numbers; both are read.
    private static long? ReadInt64(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out JsonElement value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Number when value.TryGetInt64(out long number) => number,
            JsonValueKind.String
                when long.TryParse(
                    value.GetString(),
                    System.Globalization.NumberStyles.Integer,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out long parsed
                ) => parsed,
            _ => null,
        };
    }

    private static string? ReadContent(JsonElement element, string name) =>
        element.TryGetProperty(name, out JsonElement text) ? ReadString(text, "content") : null;

    /// <summary>
    /// Converts raw streams page HTML into a list of <see cref="Contracts.Models.StreamInfo"/> objects.
    /// </summary>
    public static IReadOnlyList<Contracts.Models.StreamInfo> ExtractStreamsFromPage(string html)
    {
        IReadOnlyList<StreamPageCandidate> candidates = ExtractStreamCandidatesFromStreamsPage(
            html
        );
        List<Contracts.Models.StreamInfo> result = new(candidates.Count);
        foreach (StreamPageCandidate c in candidates)
            result.Add(ToStreamInfo(c));
        return result;
    }

    private static Contracts.Models.StreamInfo ToStreamInfo(StreamPageCandidate c)
    {
        Contracts.Models.StreamStatus status =
            c.IsLive ? Contracts.Models.StreamStatus.Live
            : c.IsUpcoming ? Contracts.Models.StreamStatus.Upcoming
            : Contracts.Models.StreamStatus.Past;

        int? viewerCount = null;
        long? viewCount = null;
        if (!string.IsNullOrWhiteSpace(c.ViewCountText))
        {
            string numericPart = new string(
                c.ViewCountText.TakeWhile(ch => char.IsDigit(ch) || ch == ',' || ch == '.')
                    .ToArray()
            )
                .Replace(",", "")
                .Replace(".", "");
            if (long.TryParse(numericPart, out long parsed))
            {
                bool isPast = status == Contracts.Models.StreamStatus.Past;
                if (isPast)
                    viewCount = parsed;
                else
                    viewerCount = (int)Math.Min(parsed, int.MaxValue);
            }
        }

        DateTimeOffset? scheduledAt = c.UpcomingStartTime.HasValue
            ? DateTimeOffset.FromUnixTimeSeconds(c.UpcomingStartTime.Value)
            : null;

        TimeSpan? duration = null;
        if (
            !string.IsNullOrWhiteSpace(c.LengthText)
            && TryParseDuration(c.LengthText!, out TimeSpan d)
        )
            duration = d;

        return new Contracts.Models.StreamInfo
        {
            LiveId = c.LiveId,
            Title = c.Title ?? string.Empty,
            ThumbnailUrl = c.ThumbnailUrl,
            Status = status,
            ViewerCount = viewerCount,
            ViewCount = viewCount,
            ScheduledAt = scheduledAt,
            PublishedTimeText = c.PublishedTimeText,
            Duration = duration,
        };
    }

    private static bool TryParseDuration(string text, out TimeSpan result)
    {
        result = TimeSpan.Zero;
        string[] parts = text.Split(':');
        if (
            parts.Length == 2
            && int.TryParse(parts[0], out int m)
            && int.TryParse(parts[1], out int s)
        )
        {
            result = new TimeSpan(0, m, s);
            return true;
        }
        if (
            parts.Length == 3
            && int.TryParse(parts[0], out int h)
            && int.TryParse(parts[1], out int mm)
            && int.TryParse(parts[2], out int ss)
        )
        {
            result = new TimeSpan(h, mm, ss);
            return true;
        }
        return false;
    }
}

internal readonly record struct StreamPageCandidate(
    string LiveId,
    bool IsLive,
    bool IsUpcoming,
    long? UpcomingStartTime,
    string? ViewCountText,
    string? Title,
    string? ThumbnailUrl,
    string? PublishedTimeText,
    string? LengthText
);
