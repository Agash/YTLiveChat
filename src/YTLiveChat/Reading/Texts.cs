using System.Globalization;
using YTLiveChat.Wire;

namespace YTLiveChat.Reading;

/// <summary>Reads YouTube's texts, images and other small values.</summary>
internal static class Texts
{
    private static readonly Uri _youTube = new("https://www.youtube.com");

    /// <summary>The text with its formatting and emoji.</summary>
    public static IReadOnlyList<MessagePart> ToParts(this TextNode? text)
    {
        if (text?.Runs is not { } runs)
        {
            return text?.SimpleText is { Length: > 0 } simple
                ? [new TextPart { Text = simple }]
                : [];
        }

        List<MessagePart> parts = [with(runs.Count)];
        foreach (TextRun run in runs)
        {
            if (run.Emoji is { } emoji)
            {
                parts.Add(ToPart(emoji));
            }
            else if (run.Text is { } words)
            {
                parts.Add(
                    new TextPart
                    {
                        Text = words,
                        Bold = run.Bold,
                        Italics = run.Italics,
                        IsDeemphasized = run.Deemphasize,
                        TextColor = ToHexColor(run.TextColor),
                        Url = run.NavigationEndpoint.ToUrl(),
                    }
                );
            }
        }

        return parts;
    }

    /// <summary>The text without its formatting; null when there is none.</summary>
    public static string? ToPlainText(this TextNode? text) =>
        text?.SimpleText ?? (text?.Runs is { Count: > 0 } ? text.ToParts().ToPlainText() : null);

    /// <summary>
    /// The number a text is about. YouTube keeps numbers and handles in runs of their own in every language ("Sent ",
    /// "5", " … gift memberships"; "… を ", "5", " 個贈りました"), so the one run that is a number is it. With two, such
    /// as a channel named with digits only, the runs cannot tell and the first number in the sentence is taken.
    /// </summary>
    public static int? Number(this TextNode? text)
    {
        int? found = null;
        foreach (TextRun run in text?.Runs ?? [])
        {
            if (Numbers.Whole(run.Text) is not { } value)
            {
                continue;
            }

            if (found is not null)
            {
                return Numbers.First(text.ToPlainText());
            }

            found = value;
        }

        return found ?? Numbers.First(text.ToPlainText());
    }

    /// <summary>The handle a text names; it has a run of its own.</summary>
    public static string? Handle(this TextNode? text)
    {
        foreach (TextRun run in text?.Runs ?? [])
        {
            if (ToHandle(run.Text) is { } handle)
            {
                return handle;
            }
        }

        return null;
    }

    /// <summary>The text itself when it is a handle.</summary>
    public static string? ToHandle(string? text) =>
        text?.Trim() is ['@', _, ..] and var handle ? handle : null;

    /// <summary>The text after a beginning; null when it begins with something else.</summary>
    public static string? After(this string? text, string beginning) =>
        text?.StartsWith(beginning, StringComparison.Ordinal) == true
            ? text[beginning.Length..].Trim()
            : null;

    /// <summary>A color of YouTube's (ARGB in a number) as six hex digits.</summary>
    public static string ToHexColor(long color) =>
        (color & 0xFFFFFF).ToString("X6", CultureInfo.InvariantCulture);

    /// <summary>A color that may be missing, as six hex digits.</summary>
    public static string? ToHexColor(long? color) => color is { } argb ? ToHexColor(argb) : null;

    /// <summary>The largest size of an image.</summary>
    public static ChatImage? ToImage(this ImageNode? image, string? alt = null) =>
        image.ToUrl() is { } url ? new ChatImage { Url = url, Alt = alt } : null;

    /// <summary>The address of an image's largest size.</summary>
    public static Uri? ToUrl(this ImageNode? image)
    {
        ImageSource? largest = null;
        foreach (ImageSource source in image?.Thumbnails ?? image?.Sources ?? [])
        {
            if (source.Url is not null && source.Width >= (largest?.Width ?? 0))
            {
                largest = source;
            }
        }

        return ToUri(largest?.Url);
    }

    /// <summary>Where a link leads, without the page YouTube puts before other sites.</summary>
    public static Uri? ToUrl(this NavigationEndpoint? endpoint)
    {
        string? address = endpoint?.CommandMetadata?.WebCommandMetadata?.Url
            ?? endpoint?.UrlEndpoint?.Url;
        if (
            address is null
            || !Uri.TryCreate(_youTube, address, out Uri? url)
            || !IsWebAddress(url)
        )
        {
            return null;
        }

        string? target =
            url.Host == _youTube.Host && url.AbsolutePath == "/redirect"
                ? url
                    .Query.TrimStart('?')
                    .Split('&')
                    .FirstOrDefault(static part => part.StartsWith("q=", StringComparison.Ordinal))
                : null;
        return target is null ? url : ToUri(Uri.UnescapeDataString(target[2..]));
    }

    /// <summary>The handle a channel's address ends with; null when it ends with something else.</summary>
    public static string? HandleIn(string? address) => ToHandle(address?.Split('/')[^1]);

    /// <summary>An address YouTube wrote, which may leave out the scheme (<c>//yt3.ggpht.com/...</c>); null for one that is not on the web.</summary>
    public static Uri? ToUri(string? address)
    {
        string? absolute = address is ['/', '/', ..] ? "https:" + address : address;
        return Uri.TryCreate(absolute, UriKind.Absolute, out Uri? uri) && IsWebAddress(uri)
            ? uri
            : null;
    }

    /// <summary>The time YouTube gives in microseconds, or <paramref name="now"/> when it gives none.</summary>
    public static DateTimeOffset ToTime(long? timestampUsec, DateTimeOffset now) =>
        timestampUsec is { } microseconds
            ? DateTimeOffset.UnixEpoch.AddTicks(microseconds * 10)
            : now;

    // A link in a message must not make the reader's program open a file or run a script.
    private static bool IsWebAddress(Uri uri) => uri.Scheme is "https" or "http";

    private static EmojiPart ToPart(Emoji emoji)
    {
        string? name = emoji switch
        {
            { Shortcuts: [var shortcut, ..] } => shortcut,
            { SearchTerms: [var term, ..] } => term,
            _ => null,
        };
        return new EmojiPart
        {
            EmojiText = (emoji.IsCustomEmoji ? name : null) ?? emoji.EmojiId ?? string.Empty,
            Url = emoji.Image.ToUrl(),
            Alt = name,
            IsCustomEmoji = emoji.IsCustomEmoji,
        };
    }
}
