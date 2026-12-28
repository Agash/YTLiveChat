using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using YTLiveChat.Reading;
using YTLiveChat.Wire;

namespace YTLiveChat.Internal;

/// <summary>Makes the requests YouTube's own pages make.</summary>
/// <param name="http">Sends them. It needs no cookies.</param>
/// <param name="address">The address of YouTube.</param>
internal sealed class InnertubeClient(HttpClient http, Uri address)
{
    // Pages are asked for in English and UTC: values are read out of YouTube's texts, whose wording differs between
    // languages, and a scheduled stream gives its start only as text. The first cookie answers the cookie notice
    // YouTube shows in the EU with "reject", which it otherwise sends instead of the page.
    private const string Cookies = "SOCS=CAI; PREF=hl=en&tz=UTC";

    // The replay page sends browsers it does not know a request to update instead of its data.
    private const string BrowserUserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/142.0.0.0 Safari/537.36";

    /// <summary>The watch page of a video, or of a channel's current stream.</summary>
    public Task<byte[]?> GetWatchPageAsync(
        LiveChatSource source,
        CancellationToken cancellationToken
    ) =>
        source.VideoId is { } video
            ? GetPageAsync(
                $"watch?v={Uri.EscapeDataString(video)}&hl=en",
                userAgent: null,
                cancellationToken
            )
            : GetPageAsync($"{PathOf(source)}/live?hl=en", userAgent: null, cancellationToken);

    /// <summary>A channel's page.</summary>
    public Task<byte[]?> GetChannelPageAsync(
        LiveChatSource channel,
        CancellationToken cancellationToken
    ) => GetPageAsync($"{PathOf(channel)}?hl=en", userAgent: null, cancellationToken);

    /// <summary>A channel's streams tab.</summary>
    public Task<byte[]?> GetStreamsPageAsync(
        LiveChatSource channel,
        CancellationToken cancellationToken
    ) => GetPageAsync($"{PathOf(channel)}/streams?hl=en", userAgent: null, cancellationToken);

    /// <summary>The page of a chat replay, with its first entries and the choice between its views.</summary>
    public Task<byte[]?> GetReplayPageAsync(
        string continuation,
        CancellationToken cancellationToken
    ) =>
        GetPageAsync(
            $"live_chat_replay?continuation={Uri.EscapeDataString(continuation)}&hl=en",
            BrowserUserAgent,
            cancellationToken
        );

    /// <summary>What happened in a chat since the last request.</summary>
    public Task<ChatResponse> GetChatAsync(
        InnertubeSettings settings,
        string continuation,
        CancellationToken cancellationToken
    ) =>
        PostAsync(
            "live_chat/get_live_chat",
            settings,
            new() { Context = ContextOf(settings), Continuation = continuation },
            WireJson.Default.ChatResponse,
            cancellationToken
        );

    /// <summary>The next entries of a chat replay from a place in the video.</summary>
    public Task<ChatResponse> GetReplayAsync(
        InnertubeSettings settings,
        string continuation,
        TimeSpan offset,
        CancellationToken cancellationToken
    ) =>
        PostAsync(
            "live_chat/get_live_chat_replay",
            settings,
            new()
            {
                Context = ContextOf(settings),
                Continuation = continuation,
                CurrentPlayerState = new()
                {
                    PlayerOffsetMs = ((long)offset.TotalMilliseconds).ToString(
                        CultureInfo.InvariantCulture
                    ),
                },
            },
            WireJson.Default.ChatResponse,
            cancellationToken
        );

    /// <summary>What the watch page shows around a stream; later requests pass on the last answer's token.</summary>
    public Task<MetadataResponse> GetMetadataAsync(
        InnertubeSettings settings,
        string videoId,
        string? continuation,
        CancellationToken cancellationToken
    ) =>
        PostAsync(
            "updated_metadata",
            settings,
            new()
            {
                Context = ContextOf(settings),
                VideoId = continuation is null ? videoId : null,
                Continuation = continuation,
            },
            WireJson.Default.MetadataResponse,
            cancellationToken
        );

    /// <summary>A video's player: some 15 KB with its live state, where the watch page is over a megabyte.</summary>
    public Task<PlayerResponse> GetPlayerAsync(
        InnertubeSettings settings,
        string videoId,
        CancellationToken cancellationToken
    ) =>
        PostAsync(
            "player",
            settings,
            new() { Context = ContextOf(settings), VideoId = videoId },
            WireJson.Default.PlayerResponse,
            cancellationToken
        );

    private static RequestContext ContextOf(InnertubeSettings settings) =>
        new()
        {
            Client = new()
            {
                ClientName = "WEB",
                ClientVersion = settings.ClientVersion,
                Hl = "en",
            },
        };

    private static string PathOf(LiveChatSource channel) =>
        channel switch
        {
            { Handle: { } handle } => '@' + Uri.EscapeDataString(handle[1..]),
            { ChannelId: { } id } => "channel/" + Uri.EscapeDataString(id),
            _ => throw new ArgumentException(
                "A channel is needed, by its handle or id.",
                nameof(channel)
            ),
        };

    private static Task<byte[]> ReadAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken
    ) =>
        response.StatusCode == HttpStatusCode.TooManyRequests
            ? throw new RateLimitedException(response.Headers.RetryAfter)
            : response.EnsureSuccessStatusCode().Content.ReadAsByteArrayAsync(cancellationToken);

    // Null for a page that does not exist.
    private async Task<byte[]?> GetPageAsync(
        string path,
        string? userAgent,
        CancellationToken cancellationToken
    )
    {
        using HttpRequestMessage request = new(HttpMethod.Get, new Uri(address, path));
        _ = request.Headers.TryAddWithoutValidation("Cookie", Cookies);
        if (userAgent is not null)
        {
            _ = request.Headers.TryAddWithoutValidation("User-Agent", userAgent);
        }

        using HttpResponseMessage response = await http.SendAsync(request, cancellationToken)
            .ConfigureAwait(false);
        return response.StatusCode == HttpStatusCode.NotFound
            ? null
            : await ReadAsync(response, cancellationToken).ConfigureAwait(false);
    }

    private async Task<T> PostAsync<T>(
        string endpoint,
        InnertubeSettings settings,
        InnertubeRequest body,
        JsonTypeInfo<T> type,
        CancellationToken cancellationToken
    )
        where T : class
    {
        using ByteArrayContent content = new(
            JsonSerializer.SerializeToUtf8Bytes(body, WireJson.Default.InnertubeRequest)
        );
        content.Headers.ContentType = new("application/json");
        string key = settings.ApiKey is { } named
            ? $"key={Uri.EscapeDataString(named)}&"
            : string.Empty;
        Uri uri = new(address, $"youtubei/v1/{endpoint}?{key}prettyPrint=false");
        using HttpResponseMessage response = await http.PostAsync(uri, content, cancellationToken)
            .ConfigureAwait(false);
        byte[] json = await ReadAsync(response, cancellationToken).ConfigureAwait(false);
        return JsonSerializer.Deserialize(json, type)
            ?? throw new JsonException($"YouTube answered {endpoint} with null.");
    }
}
