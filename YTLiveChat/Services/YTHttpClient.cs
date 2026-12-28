using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using YTLiveChat.Contracts;
using YTLiveChat.Helpers;
using YTLiveChat.Models;
using YTLiveChat.Models.Response;

namespace YTLiveChat.Services;

/// <summary>
/// Client for making HTTP requests to YouTube's internal InnerTube API endpoints for live chat.
/// </summary>
/// <param name="httpClient">An instance of <see cref="HttpClient"/> configured with the base YouTube URL. Its lifetime should be managed externally.</param>
/// <param name="logger">An optional logger instance.</param>
/// <exception cref="ArgumentNullException">Thrown if httpClient is null.</exception>
public class YTHttpClient(HttpClient httpClient, ILogger<YTHttpClient>? logger = null)
{
    private readonly HttpClient _httpClient = httpClient
        ?? throw new ArgumentNullException(nameof(httpClient), "HttpClient cannot be null.");
    private readonly ILogger<YTHttpClient> _logger = logger ?? NullLogger<YTHttpClient>.Instance;

    private static readonly JsonSerializerOptions s_jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        TypeInfoResolver = YTLiveChatJsonSerializerContext.Default,
    };

    // YouTube's own texts (membership notices, gift labels, poll metadata, counts) are requested in English: the
    // parser reads values out of them, and their wording differs per language.
    private const string InterfaceLanguage = "en";

#if DEBUG
    private const string PrettyPrintQueryValue = "true";
#else
    private const string PrettyPrintQueryValue = "false";
#endif

    /// <summary>
    /// Fetches the latest live chat messages and continuation token based on the provided options.
    /// </summary>
    /// <param name="options">The fetch options containing API key, context, and continuation token.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>The deserialized <see cref="LiveChatResponse"/> and the raw JSON it was read from.</returns>
    /// <exception cref="RateLimitedException">YouTube limits this address (429).</exception>
    /// <exception cref="HttpRequestException">The request failed or returned a non-success status.</exception>
    /// <exception cref="JsonException">The answer is not a chat response.</exception>
    public virtual async Task<(LiveChatResponse Response, string RawJson)> GetLiveChatAsync(
        FetchOptions options,
        CancellationToken cancellationToken = default
    )
    {
        LiveChatRequest payload = new()
        {
            Context = CreateContext(options),
            Continuation = options.Continuation,
        };
        string rawJson = await PostAsync(
                "live_chat/get_live_chat",
                options,
                payload,
                YTLiveChatJsonSerializerContext.Default.LiveChatRequest,
                cancellationToken
            )
            .ConfigureAwait(false);
        LiveChatResponse response = JsonSerializer.Deserialize(
            rawJson,
            YTLiveChatJsonSerializerContext.Default.LiveChatResponse
        ) ?? throw new JsonException("YouTube answered the chat request with null.");
        return (response, rawJson);
    }

    // The replay page answers older or unknown browsers with an "update your browser" page instead of its data.
    private const string BrowserUserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/142.0.0.0 Safari/537.36";

    /// <summary>
    /// Fetches a chat replay page (<c>/live_chat_replay</c>) for the replay continuation a past stream's watch page
    /// names; it holds the first replay entries and the view selector.
    /// </summary>
    public virtual async Task<string> GetReplayPageAsync(
        string continuation,
        CancellationToken cancellationToken = default
    ) =>
        await GetStringStatelessAsync(
                $"/live_chat_replay?continuation={Uri.EscapeDataString(continuation)}&hl={InterfaceLanguage}",
                cancellationToken,
                BrowserUserAgent
            )
            .ConfigureAwait(false);

    /// <summary>
    /// Fetches the next chat replay entries (<c>get_live_chat_replay</c>) after <paramref name="playerOffsetMs"/>.
    /// </summary>
    /// <returns>The raw JSON.</returns>
    /// <exception cref="HttpRequestException">The request failed or returned a non-success status.</exception>
    public virtual async Task<string> GetLiveChatReplayAsync(
        FetchOptions options,
        long playerOffsetMs,
        CancellationToken cancellationToken = default
    )
    {
        ReplayRequest payload = new()
        {
            Context = CreateContext(options),
            Continuation = options.Continuation,
            CurrentPlayerState = new PlayerState
            {
                PlayerOffsetMs = playerOffsetMs.ToString(
                    System.Globalization.CultureInfo.InvariantCulture
                ),
            },
        };
        return await PostAsync(
                "live_chat/get_live_chat_replay",
                options,
                payload,
                YTLiveChatJsonSerializerContext.Default.ReplayRequest,
                cancellationToken
            )
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Fetches the innertube <c>updated_metadata</c> response for the stream in <paramref name="options"/>: the
    /// first request names the video, later ones pass the continuation the previous response returned.
    /// </summary>
    /// <returns>The raw JSON.</returns>
    /// <exception cref="HttpRequestException">The request failed or returned a non-success status.</exception>
    public virtual async Task<string> GetUpdatedMetadataAsync(
        FetchOptions options,
        string? continuation,
        CancellationToken cancellationToken = default
    )
    {
        MetadataRequest payload = new()
        {
            Context = CreateContext(options),
            VideoId = continuation is null ? options.LiveId : null,
            Continuation = continuation,
        };
        return await PostAsync(
                "updated_metadata",
                options,
                payload,
                YTLiveChatJsonSerializerContext.Default.MetadataRequest,
                cancellationToken
            )
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Fetches the innertube <c>player</c> response for the stream in <paramref name="options"/>: about 15 KB of
    /// JSON carrying its live state (<c>liveBroadcastDetails</c>), where the watch page is over a megabyte.
    /// </summary>
    /// <returns>The raw JSON.</returns>
    /// <exception cref="HttpRequestException">The request failed or returned a non-success status.</exception>
    public virtual async Task<string> GetPlayerAsync(
        FetchOptions options,
        CancellationToken cancellationToken = default
    )
    {
        PlayerRequest payload = new()
        {
            Context = CreateContext(options),
            VideoId = options.LiveId,
        };
        return await PostAsync(
                "player",
                options,
                payload,
                YTLiveChatJsonSerializerContext.Default.PlayerRequest,
                cancellationToken
            )
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Fetches the initial HTML page for a given channel handle, ID, or video ID to extract initial chat options.
    /// </summary>
    /// <param name="handle">The channel handle (e.g., "@ChannelHandle").</param>
    /// <param name="channelId">The channel ID (e.g., "UCxxxxxxxxxxxxxxx").</param>
    /// <param name="liveId">The video ID of the live stream.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>The raw HTML content of the page.</returns>
    /// <exception cref="ArgumentException">Thrown if none of handle, channelId, or liveId are provided.</exception>
    public virtual async Task<string> GetOptionsAsync(
        string? handle,
        string? channelId,
        string? liveId,
        CancellationToken cancellationToken = default
    )
    {
        string urlPath = BuildLivePagePath(handle, channelId, liveId);
        return await GetPageHtmlWithConsentFallbackAsync(urlPath, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Fetches the channel home page HTML for a given handle or channel ID, in English (<c>hl=en</c>) so its counts
    /// can be read.
    /// </summary>
    public virtual async Task<string> GetChannelPageAsync(
        string? handle,
        string? channelId,
        CancellationToken cancellationToken = default
    )
    {
        string urlPath = BuildChannelHomePath(handle, channelId) + "?hl=en";
        return await GetPageHtmlWithConsentFallbackAsync(urlPath, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Fetches the streams tab HTML page for a given channel handle or ID.
    /// </summary>
    public virtual async Task<string> GetStreamsPageAsync(
        string? handle,
        string? channelId,
        CancellationToken cancellationToken = default
    )
    {
        // In English and in UTC: an upcoming entry gives its start only as text
        // ("Scheduled for 12/22/26, 1:00 AM"), written in the language and time zone of the request.
        string urlPath = BuildStreamsPagePath(handle, channelId) + "?hl=en";
        return await GetPageHtmlWithConsentFallbackAsync(
                urlPath,
                cancellationToken,
                cookie: "PREF=hl=en&tz=UTC"
            )
            .ConfigureAwait(false);
    }

    private async Task<string> GetPageHtmlWithConsentFallbackAsync(
        string urlPath,
        CancellationToken cancellationToken,
        string? cookie = null
    )
    {
        // Always fetch channel/watch pages with a stateless client to avoid cookie-driven
        // consent interstitial loops between monitor probes.
        string html = await GetStringStatelessAsync(urlPath, cancellationToken, cookie: cookie)
            .ConfigureAwait(false);
        if (!IsConsentInterstitialPage(html))
        {
            return html;
        }

        _logger.LogWarning(
            "Stateless fetch returned YouTube consent interstitial for {UrlPath}. Retrying with configured HttpClient.",
            urlPath
        );

        string fallbackHtml = await GetStringAsync(urlPath, cancellationToken)
            .ConfigureAwait(false);
        if (!IsConsentInterstitialPage(fallbackHtml))
        {
            return fallbackHtml;
        }

        _logger.LogWarning(
            "Configured HttpClient fallback still returned consent interstitial for {UrlPath}.",
            urlPath
        );
        return fallbackHtml;
    }

    private async Task<string> GetStringAsync(string urlPath, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _httpClient
            .GetAsync(urlPath, cancellationToken)
            .ConfigureAwait(false);
        return await ReadAsync(response, cancellationToken).ConfigureAwait(false);
    }

    private async Task<string> GetStringStatelessAsync(
        string urlPath,
        CancellationToken cancellationToken,
        string? userAgent = null,
        string? cookie = null
    )
    {
        HttpClientHandler handler = new()
        {
            UseCookies = false,
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
        };

        using HttpClient statelessClient = new(handler)
        {
            BaseAddress = _httpClient.BaseAddress,
            Timeout = _httpClient.Timeout,
        };

        using HttpRequestMessage request = new(HttpMethod.Get, urlPath);
        if (userAgent is not null)
        {
            _ = request.Headers.TryAddWithoutValidation("User-Agent", userAgent);
        }

        if (cookie is not null)
        {
            // The handler keeps no cookies; a preference cookie is sent as a plain header.
            _ = request.Headers.TryAddWithoutValidation("Cookie", cookie);
        }
#if NETSTANDARD2_1 || NETSTANDARD2_0
        using HttpResponseMessage response = await statelessClient
            .SendAsync(request)
            .ConfigureAwait(false);
#else
        using HttpResponseMessage response = await statelessClient
            .SendAsync(request, cancellationToken)
            .ConfigureAwait(false);
#endif
        return await ReadAsync(response, cancellationToken).ConfigureAwait(false);
    }

    private static RequestContext CreateContext(FetchOptions options) =>
        new()
        {
            Client = new ClientInfo
            {
                ClientVersion = options.ClientVersion,
                ClientName = "WEB",
                Hl = InterfaceLanguage,
            },
        };

    private async Task<string> PostAsync<TPayload>(
        string endpoint,
        FetchOptions options,
        TPayload payload,
        JsonTypeInfo<TPayload> payloadType,
        CancellationToken cancellationToken
    )
    {
        using StringContent content = new(
            JsonSerializer.Serialize(payload, payloadType),
            System.Text.Encoding.UTF8,
            "application/json"
        );
        using HttpResponseMessage response = await _httpClient
            .PostAsync(
                $"/youtubei/v1/{endpoint}?key={options.ApiKey}&prettyPrint={PrettyPrintQueryValue}",
                content,
                cancellationToken
            )
            .ConfigureAwait(false);
        return await ReadAsync(response, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<string> ReadAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken
    )
    {
        // 429 has no name in netstandard2.0's HttpStatusCode.
        if ((int)response.StatusCode == 429)
        {
            throw new RateLimitedException(response.Headers.RetryAfter);
        }

        _ = response.EnsureSuccessStatusCode();
#if NETSTANDARD2_1 || NETSTANDARD2_0
        cancellationToken.ThrowIfCancellationRequested();
        return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
#else
        return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
#endif
    }

    private static bool IsConsentInterstitialPage(string html) =>
        html.Contains("consent.youtube.com", StringComparison.OrdinalIgnoreCase)
        || html.Contains("Before you continue to YouTube", StringComparison.OrdinalIgnoreCase);

    private static string BuildLivePagePath(string? handle, string? channelId, string? liveId)
    {
        if (!string.IsNullOrEmpty(handle))
        {
            string normalizedHandle = handle!.StartsWith("@", StringComparison.Ordinal)
                ? handle
                : '@' + handle;
            return $"/{normalizedHandle}/live";
        }

        return !string.IsNullOrEmpty(channelId) ? $"/channel/{channelId}/live"
            : !string.IsNullOrEmpty(liveId) ? $"/watch?v={liveId}"
            : throw new ArgumentException(
                "At least one identifier (handle, channelId, or liveId) must be provided."
            );
    }

    private static string BuildChannelHomePath(string? handle, string? channelId)
    {
        if (!string.IsNullOrEmpty(handle))
        {
            string normalizedHandle = handle!.StartsWith("@", StringComparison.Ordinal)
                ? handle
                : '@' + handle;
            return $"/{normalizedHandle}";
        }

        return !string.IsNullOrEmpty(channelId)
            ? $"/channel/{channelId}"
            : throw new ArgumentException("A channel handle or channelId must be provided.");
    }

    private static string BuildStreamsPagePath(string? handle, string? channelId)
    {
        if (!string.IsNullOrEmpty(handle))
        {
            string normalizedHandle = handle!.StartsWith("@", StringComparison.Ordinal)
                ? handle
                : '@' + handle;
            return $"/{normalizedHandle}/streams";
        }

        return !string.IsNullOrEmpty(channelId)
            ? $"/channel/{channelId}/streams"
            : throw new ArgumentException("A channel handle or channelId must be provided.");
    }
}
