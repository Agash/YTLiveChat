using System.Globalization;

namespace YTLiveChat.Reading;

/// <summary>Reads amounts of money as YouTube writes them: "$5.00", "CA$10.00", "¥1,000", "SEK 50.00".</summary>
internal static class Money
{
    // The first group is what YouTube writes in English (from the Unicode data its pages use); the rest are the signs
    // of Google's own formatting library, for currencies the first does not cover.
    private static readonly Dictionary<string, string> _currencies = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        ["$"] = "USD",
        ["A$"] = "AUD",
        ["CA$"] = "CAD",
        ["CFPF"] = "XPF",
        ["CN¥"] = "CNY",
        ["EC$"] = "XCD",
        ["FCFA"] = "XAF",
        ["HK$"] = "HKD",
        ["MX$"] = "MXN",
        ["NT$"] = "TWD",
        ["NZ$"] = "NZD",
        ["R$"] = "BRL",
        ["£"] = "GBP",
        ["¥"] = "JPY",
        ["₩"] = "KRW",
        ["₪"] = "ILS",
        ["₫"] = "VND",
        ["€"] = "EUR",
        ["₱"] = "PHP",
        ["₹"] = "INR",
        ["AU$"] = "AUD",
        ["Tk"] = "BDT",
        ["lev"] = "BGN",
        ["FrCD"] = "CDF",
        ["CL$"] = "CLP",
        ["RMB¥"] = "CNY",
        ["COL$"] = "COP",
        ["Kč"] = "CZK",
        ["kr."] = "DKK",
        ["RD$"] = "DOP",
        ["LE"] = "EGP",
        ["Birr"] = "ETB",
        ["GB£"] = "GBP",
        ["kn"] = "HRK",
        ["Ft"] = "HUF",
        ["Rp"] = "IDR",
        ["IL₪"] = "ILS",
        ["Rs"] = "INR",
        ["JP¥"] = "JPY",
        ["KR₩"] = "KRW",
        ["SLRs"] = "LKR",
        ["Lt"] = "LTL",
        ["MN₮"] = "MNT",
        ["Rf"] = "MVR",
        ["Mex$"] = "MXN",
        ["RM"] = "MYR",
        ["NOkr"] = "NOK",
        ["kr"] = "SEK",
        ["B/."] = "PAB",
        ["S/."] = "PEN",
        ["PKRs."] = "PKR",
        ["zł"] = "PLN",
        ["din"] = "RSD",
        ["SAR"] = "SAR",
        ["S$"] = "SGD",
        ["TSh"] = "TZS",
        ["грн."] = "UAH",
        ["US$"] = "USD",
        ["$U"] = "UYU",
        ["VN₫"] = "VND",
        ["Af."] = "AFN",
        ["dram"] = "AMD",
        ["NAf."] = "ANG",
        ["Kz"] = "AOA",
        ["AR$"] = "ARS",
        ["Afl."] = "AWG",
        ["KM"] = "BAM",
        ["Bds$"] = "BBD",
        ["FBu"] = "BIF",
        ["BD$"] = "BMD",
        ["B$"] = "BND",
        ["Bs"] = "BOB",
        ["BS$"] = "BSD",
        ["Nu."] = "BTN",
        ["pula"] = "BWP",
        ["BZ$"] = "BZD",
        ["UF"] = "CLF",
        ["CUC$"] = "CUC",
        ["CU$"] = "CUP",
        ["Esc"] = "CVE",
        ["Fdj"] = "DJF",
        ["Nfk"] = "ERN",
        ["FJ$"] = "FJD",
        ["FK£"] = "FKP",
        ["GHS"] = "GHS",
        ["GI£"] = "GIP",
        ["FG"] = "GNF",
        ["Q"] = "GTQ",
        ["GY$"] = "GYD",
        ["L"] = "HNL",
        ["Ksh"] = "KES",
        ["KGS"] = "KGS",
        ["Riel"] = "KHR",
        ["CF"] = "KMF",
        ["KY$"] = "KYD",
        ["L$"] = "LRD",
        ["LSL"] = "LSL",
        ["LD"] = "LYD",
        ["dh"] = "MAD",
        ["MDL"] = "MDL",
        ["Ar"] = "MGA",
        ["K"] = "MMK",
        ["MOP$"] = "MOP",
        ["MURs"] = "MUR",
        ["MWK"] = "MWK",
        ["MTn"] = "MZN",
        ["N$"] = "NAD",
        ["NG₦"] = "NGN",
        ["C$"] = "CAD",
        ["NPRs"] = "NPR",
        ["QR"] = "QAR",
        ["RF"] = "RWF",
        ["SI$"] = "SBD",
        ["SH£"] = "SHP",
        ["SR$"] = "SRD",
        ["SY£"] = "SYP",
        ["T$"] = "TOP",
        ["TT$"] = "TTD",
        ["soʻm"] = "UZS",
        ["VT"] = "VUV",
        ["WS$"] = "WST",
        ["Z$"] = "ZWD",
    };

    /// <summary>
    /// The amount and its ISO 4217 code. A sign that is not known has no code: guessing one would mislabel the amount.
    /// </summary>
    public static (decimal? Value, string? Currency) Read(string text)
    {
        int start = 0;
        while (start < text.Length && !IsDigit(text[start]))
        {
            start++;
        }

        int end = start;
        while (
            end < text.Length
            && (IsDigit(text[end]) || text[end] is '.' or ',' || char.IsWhiteSpace(text[end]))
        )
        {
            end++;
        }

        string sign = WithoutSpaces(text[..start] + text[end..]);
        string? currency = sign switch
        {
            _ when _currencies.TryGetValue(sign, out string? code) => code,
            [>= 'A' and <= 'Z', >= 'A' and <= 'Z', >= 'A' and <= 'Z'] => sign,
            _ => null,
        };
        return (ToValue(WithoutSpaces(text[start..end]).TrimEnd('.', ',')), currency);
    }

    // "1,234.56", "1.234,56", "1,234" and "5,00": the last mark separates the decimals when both kinds occur, and
    // otherwise unless three digits follow it. A single dot always does, as the amounts are asked for in English.
    private static decimal? ToValue(string number)
    {
        int last = number.AsSpan().LastIndexOfAny('.', ',');
        if (last >= 0)
        {
            char mark = number[last];
            bool isOnlyKind = !number.Contains(mark == '.' ? ',' : '.', StringComparison.Ordinal);
            bool isSingleDot = mark == '.' && number.IndexOf('.', StringComparison.Ordinal) == last;
            bool groups = isOnlyKind && !isSingleDot && number.Length - last - 1 == 3;
            number = Digits(number[..last]) + (groups ? string.Empty : ".") + number[(last + 1)..];
        }

        return decimal.TryParse(
            number,
            NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out decimal value
        )
            ? value
            : null;
    }

    private static string Digits(string text) => string.Concat(text.Where(IsDigit));

    private static bool IsDigit(char c) => c is >= '0' and <= '9';

    private static string WithoutSpaces(string text) =>
        string.Concat(text.Where(static c => !char.IsWhiteSpace(c)));
}
