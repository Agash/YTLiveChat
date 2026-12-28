using System.Globalization;

namespace YTLiveChat.Tools.Checks;

/// <summary>Videos that stay as they are.</summary>
internal static class Samples
{
    /// <summary>A stream that never ends.</summary>
    public const string Endless = "4t4AQ15yj1M";

    /// <summary>The channel of <see cref="Endless"/>, live with several streams at once that never end.</summary>
    public const string EndlessChannel = "@LofiGirl";

    /// <summary>Another of its streams.</summary>
    public const string OtherEndless = "rFZHOHl-L8A";

    /// <summary>A stream that is over, with its replay.</summary>
    public const string Past = "9vqIZADqR7Y";

    /// <summary>An uploaded video.</summary>
    public const string Upload = "jNQXAC9IVRw";

    /// <summary>No video.</summary>
    public const string Missing = "aaaaaaaaaaa";

    public static string Describe(StreamDetails details) =>
        $"{details.VideoId} of {details.ChannelHandle ?? details.ChannelTitle}: "
        + $"viewers {Show(details.ViewerCount)}, views {Show(details.ViewCount)}, likes {Show(details.LikeCount)}, "
        + $"category {details.Category ?? "-"}, {details.Tags.Count} tags";

    public static string Show(long? number) =>
        number?.ToString("N0", CultureInfo.InvariantCulture) ?? "-";
}
