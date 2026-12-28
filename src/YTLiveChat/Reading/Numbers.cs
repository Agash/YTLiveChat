using System.Globalization;

namespace YTLiveChat.Reading;

/// <summary>Reads numbers out of YouTube's texts.</summary>
internal static class Numbers
{
    private static readonly (string Letter, string Word, decimal Factor)[] _shortened =
    [
        ("K", " thousand", 1_000),
        ("M", " million", 1_000_000),
        ("B", " billion", 1_000_000_000),
    ];

    /// <summary>
    /// A count as YouTube writes it in English at the start of a text: "25,066 watching", "1.16M subscribers", "1.16
    /// million subscribers", "1 vote". A shortened one is as exact as its digits.
    /// </summary>
    public static long? EnglishCount(string? text)
    {
        ReadOnlySpan<char> rest = text.AsSpan().Trim();
        int length = 0;
        while (length < rest.Length && rest[length] is (>= '0' and <= '9') or ',' or '.')
        {
            length++;
        }

        ReadOnlySpan<char> after = rest[length..];
        decimal factor = 1;
        foreach ((string letter, string word, decimal thousands) in _shortened)
        {
            if (
                after.StartsWith(letter, StringComparison.Ordinal)
                || after.StartsWith(word, StringComparison.Ordinal)
            )
            {
                after = after[(after[0] == ' ' ? word.Length : letter.Length)..];
                factor = thousands;
                break;
            }
        }

        return
            (after.IsEmpty || char.IsWhiteSpace(after[0]))
            && decimal.TryParse(
                rest[..length],
                NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands,
                CultureInfo.InvariantCulture,
                out decimal number
            )
            ? (long)decimal.Round(number * factor, MidpointRounding.ToEven)
            : null;
    }

    /// <summary>The whole number a text consists of, in digits of any script; null when it has anything else.</summary>
    public static int? Whole(string? text) => Read(text, wholeText: true);

    /// <summary>The first whole number anywhere in a text: "Member for 1 month", "عضو به‌مدت ۱ ماه".</summary>
    public static int? First(string? text) => Read(text, wholeText: false);

    // Separators and marks for the writing direction around the digits are ignored. Bengali, Persian, Devanagari and
    // Burmese texts use digits of their own.
    private static int? Read(string? text, bool wholeText)
    {
        long value = 0;
        bool inNumber = false;
        bool ended = false;
        ReadOnlySpan<char> rest = text.AsSpan();
        for (; !rest.IsEmpty; rest = rest[1..])
        {
            char c = rest[0];
            if (char.IsDigit(c) && !ended)
            {
                value = (value * 10) + (long)char.GetNumericValue(c);
                inNumber = true;
                if (value > int.MaxValue)
                {
                    return null;
                }
            }
            else if (inNumber && c is ',' or '.' or '\'' or '\u00a0' or '\u202f' or '\u066c')
            {
                // Between groups of digits; after the last one it ends nothing.
            }
            else if (inNumber && !ended && IsThousandsSpace(rest))
            {
                // "1 000"; in "5 2434" the space ends the number.
            }
            else if (char.IsWhiteSpace(c) || char.GetUnicodeCategory(c) == UnicodeCategory.Format)
            {
                ended |= inNumber;
            }
            else if (wholeText)
            {
                return null;
            }
            else
            {
                ended |= inNumber;
            }
        }

        return inNumber ? (int)value : null;
    }

    // Three digits follow and nothing else that belongs to the number.
    private static bool IsThousandsSpace(ReadOnlySpan<char> text) =>
        text is [' ', var a, var b, var c, .. var after]
        && char.IsDigit(a)
        && char.IsDigit(b)
        && char.IsDigit(c)
        && (after.IsEmpty || !char.IsDigit(after[0]));
}
