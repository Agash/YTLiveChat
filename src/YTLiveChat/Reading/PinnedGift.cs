namespace YTLiveChat.Reading;

/// <summary>What the ticker tells about a pinned gift.</summary>
/// <param name="Id">The id of the gift's chat message.</param>
/// <param name="Duration">How long the gift stays pinned.</param>
/// <param name="AuthorChannelId">The sender's channel id.</param>
/// <param name="BackgroundColors">The gradient of the gift's card, as hex codes.</param>
internal sealed record PinnedGift(
    string Id,
    TimeSpan Duration,
    string? AuthorChannelId,
    IReadOnlyList<string> BackgroundColors
);
