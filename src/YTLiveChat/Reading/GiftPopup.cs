namespace YTLiveChat.Reading;

/// <summary>A gift's popup: who sent which gift, and how many so far.</summary>
/// <param name="Id">The popup's own id.</param>
/// <param name="AuthorHandle">The sender's handle.</param>
/// <param name="AuthorChannelId">The sender's channel id.</param>
/// <param name="GiftKey">The gift's key.</param>
/// <param name="ComboCount">How many were sent.</param>
internal sealed record GiftPopup(
    string Id,
    string AuthorHandle,
    string? AuthorChannelId,
    string? GiftKey,
    int ComboCount
);
