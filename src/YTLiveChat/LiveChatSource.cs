using System.Diagnostics.CodeAnalysis;

namespace YTLiveChat;

/// <summary>Whose chat to read: a channel, by its handle or id, or one video.</summary>
public sealed record LiveChatSource
{
    private const int VideoIdLength = 11;
    private const int ChannelIdLength = 24;

    private LiveChatSource() { }

    /// <summary>Gets the channel's handle with its <c>@</c>, when the source is one.</summary>
    public string? Handle { get; private init; }

    /// <summary>Gets the channel's id (<c>UC...</c>), when the source is one.</summary>
    public string? ChannelId { get; private init; }

    /// <summary>Gets the video's id, when the source is one.</summary>
    public string? VideoId { get; private init; }

    /// <summary>Gets a value indicating whether the source is a channel, whose current stream is looked up.</summary>
    public bool IsChannel => VideoId is null;

    /// <summary>A channel by its handle.</summary>
    /// <param name="handle">The handle, with or without its <c>@</c>.</param>
    /// <returns>The source.</returns>
    public static LiveChatSource FromHandle(string handle)
    {
        string name = Required(handle, nameof(handle));
        return new() { Handle = name is ['@', ..] ? name : '@' + name };
    }

    /// <summary>A channel by its id.</summary>
    /// <param name="channelId">The id, <c>UC...</c>.</param>
    /// <returns>The source.</returns>
    public static LiveChatSource FromChannelId(string channelId) =>
        new() { ChannelId = Required(channelId, nameof(channelId)) };

    /// <summary>One video.</summary>
    /// <param name="videoId">The video's id.</param>
    /// <returns>The source.</returns>
    public static LiveChatSource FromVideoId(string videoId) =>
        new() { VideoId = Required(videoId, nameof(videoId)) };

    /// <summary>Reads a source as people write it; see <see cref="TryParse"/>.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The source.</returns>
    /// <exception cref="FormatException">The text names neither a channel nor a video.</exception>
    public static LiveChatSource Parse(string text) =>
        TryParse(text, out LiveChatSource? source)
            ? source
            : throw new FormatException($"'{text}' names neither a YouTube channel nor a video.");

    /// <summary>
    /// Reads a source as people write it: a link to a video, a stream or a channel, a channel id, a video id or a
    /// handle. A handle without its <c>@</c> is taken for a video id when it is 11 characters long.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="source">The source.</param>
    /// <returns>Whether the text names one.</returns>
    public static bool TryParse(string? text, [NotNullWhen(true)] out LiveChatSource? source)
    {
        string name = text?.Trim() ?? string.Empty;
        source = name switch
        {
            _ when name.Contains('/', StringComparison.Ordinal) => FromLink(name),
            _ when IsHandle(name) => FromHandle(name),
            _ when IsChannelId(name) => FromChannelId(name),
            _ when IsVideoId(name) => FromVideoId(name),
            _ when IsHandle('@' + name) => FromHandle(name),
            _ => null,
        };
        return source is not null;
    }

    /// <summary>The handle, channel id or video id.</summary>
    /// <returns>The text.</returns>
    public override string ToString() => Handle ?? ChannelId ?? VideoId ?? string.Empty;

    private static LiveChatSource? FromLink(string text)
    {
        string absolute = text.Contains("://", StringComparison.Ordinal) ? text : "https://" + text;
        if (
            !Uri.TryCreate(absolute, UriKind.Absolute, out Uri? link)
            || link.Scheme is not ("https" or "http")
        )
        {
            return null;
        }

        string[] path = Uri.UnescapeDataString(link.AbsolutePath)
            .Split(['/'], StringSplitOptions.RemoveEmptyEntries);
        if (IsHost(link, "youtu.be"))
        {
            return path is [var shared, ..] && IsVideoId(shared) ? FromVideoId(shared) : null;
        }

        if (!IsHost(link, "youtube.com"))
        {
            return null;
        }

        return path switch
        {
            ["watch", ..] => VideoInQuery(link.Query) is { } watched ? FromVideoId(watched) : null,
            ["live" or "embed" or "video" or "shorts" or "v", var video, ..]
                when IsVideoId(video) => FromVideoId(video),
            ["channel", var channel, ..] when IsChannelId(channel) => FromChannelId(channel),
            [var handle, ..] when IsHandle(handle) => FromHandle(handle),
            _ => null,
        };
    }

    private static bool IsHost(Uri link, string host) =>
        link.Host.Equals(host, StringComparison.OrdinalIgnoreCase)
        || link.Host.EndsWith('.' + host, StringComparison.OrdinalIgnoreCase);

    private static string? VideoInQuery(string query)
    {
        foreach (string part in query.TrimStart('?').Split('&'))
        {
            if (part is ['v', '=', .. var video] && IsVideoId(video))
            {
                return video;
            }
        }

        return null;
    }

    private static bool IsVideoId(string text) => text.Length == VideoIdLength && IsBase64Url(text);

    private static bool IsChannelId(string text) =>
        text.Length == ChannelIdLength && text is ['U', 'C', ..] && IsBase64Url(text);

    private static bool IsBase64Url(string text)
    {
        foreach (char c in text)
        {
            if (
                c
                is not (
                    (>= 'a' and <= 'z')
                    or (>= 'A' and <= 'Z')
                    or (>= '0' and <= '9')
                    or '-'
                    or '_'
                )
            )
            {
                return false;
            }
        }

        return true;
    }

    // A handle has 3 to 30 letters or digits of any script, with '_', '-', '.' and '·' between them.
    private static bool IsHandle(string text)
    {
        if (text is not ['@', _, _, _, ..] || text.Length > 31)
        {
            return false;
        }

        foreach (char c in text.AsSpan(1))
        {
            if (
                !char.IsLetterOrDigit(c)
                && !char.IsSurrogate(c)
                && c is not ('_' or '-' or '.' or '·')
            )
            {
                return false;
            }
        }

        return true;
    }

    private static string Required(string value, string parameter) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("A value is required.", parameter)
            : value.Trim();
}
