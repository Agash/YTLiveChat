using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using YTLiveChat.Wire;

namespace YTLiveChat.Reading;

/// <summary>Finds the data YouTube puts into its pages for their own scripts.</summary>
internal static class PageContent
{
    /// <summary>The data the page is drawn from.</summary>
    /// <exception cref="LiveChatException">The page has none.</exception>
    public static T InitialData<T>(ReadOnlySpan<byte> page, JsonTypeInfo<T> type)
        where T : class
    {
        Utf8JsonReader reader = InitialDataReader(page);
        return JsonSerializer.Deserialize(ref reader, type) ?? throw NoData(page);
    }

    /// <summary>The data the page is drawn from, as a reader before its first token.</summary>
    /// <exception cref="LiveChatException">The page has none.</exception>
    public static Utf8JsonReader InitialDataReader(ReadOnlySpan<byte> page)
    {
        ReadOnlySpan<byte> json = ValueOf(page, "ytInitialData"u8);
        if (json.IsEmpty)
        {
            json = ElementOf(page, "id=\"yt-initial-data\""u8);
        }

        return json.IsEmpty ? throw NoData(page) : new Utf8JsonReader(json);
    }

    /// <summary>The player's state in a watch page.</summary>
    public static PlayerResponse? Player(ReadOnlySpan<byte> page)
    {
        ReadOnlySpan<byte> json = ValueOf(page, "ytInitialPlayerResponse"u8);
        if (json.IsEmpty)
        {
            return null;
        }

        // The reader stops after the object; the rest of the page follows it.
        Utf8JsonReader reader = new(json);
        return JsonSerializer.Deserialize(ref reader, WireJson.Default.PlayerResponse);
    }

    /// <summary>A text of the page's settings, <c>"NAME":"value"</c>.</summary>
    public static string? Setting(ReadOnlySpan<byte> page, ReadOnlySpan<byte> name)
    {
        while (page.IndexOf(name) is >= 0 and int at)
        {
            page = page[(at + name.Length)..];
            ReadOnlySpan<byte> rest = page;
            if (Take(ref rest, (byte)'"') && Take(ref rest, (byte)':') && Take(ref rest, (byte)'"'))
            {
                int end = rest.IndexOf((byte)'"');
                return end > 0 ? Encoding.UTF8.GetString(rest[..end]) : null;
            }
        }

        return null;
    }

    // Instead of the page YouTube can ask to choose about cookies.
    private static LiveChatException NoData(ReadOnlySpan<byte> page) =>
        new(
            LiveChatFailure.UnexpectedAnswer,
            page.IndexOf("ytInitialData"u8) < 0 && page.IndexOf("consent.youtube.com"u8) >= 0
                ? "YouTube shows its cookie notice instead of the page."
                : "YouTube's page has no data."
        );

    // Some pages, since December 2026, have the data in an element of its own:
    // <script id="yt-initial-data" type="application/json">{...}</script>.
    private static ReadOnlySpan<byte> ElementOf(ReadOnlySpan<byte> page, ReadOnlySpan<byte> id)
    {
        int at = page.IndexOf(id);
        ReadOnlySpan<byte> rest = at < 0 ? default : page[at..];
        int end = rest.IndexOf((byte)'>');
        rest = end < 0 ? default : SkipSpaces(rest[(end + 1)..]);
        return rest is [(byte)'{', ..] ? rest : default;
    }

    // The page names the variable more than once; the one that matters is followed by "= {", after a closing "] where
    // it is written as window["ytInitialData"].
    private static ReadOnlySpan<byte> ValueOf(ReadOnlySpan<byte> page, ReadOnlySpan<byte> name)
    {
        while (page.IndexOf(name) is >= 0 and int at)
        {
            page = page[(at + name.Length)..];
            ReadOnlySpan<byte> rest = page;
            if (Take(ref rest, (byte)'"'))
            {
                _ = Take(ref rest, (byte)']');
            }

            if (Take(ref rest, (byte)'='))
            {
                rest = SkipSpaces(rest);
                if (rest is [(byte)'{', ..])
                {
                    return rest;
                }
            }
        }

        return default;
    }

    private static bool Take(ref ReadOnlySpan<byte> text, byte expected)
    {
        ReadOnlySpan<byte> rest = SkipSpaces(text);
        if (rest.IsEmpty || rest[0] != expected)
        {
            return false;
        }

        text = rest[1..];
        return true;
    }

    private static ReadOnlySpan<byte> SkipSpaces(ReadOnlySpan<byte> text)
    {
        while (text is [(byte)' ' or (byte)'\r' or (byte)'\n' or (byte)'\t', ..])
        {
            text = text[1..];
        }

        return text;
    }
}
