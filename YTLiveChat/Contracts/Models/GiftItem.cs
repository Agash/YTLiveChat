namespace YTLiveChat.Contracts.Models;

/// <summary>
/// Represents a virtual gift sent by a viewer using YouTube Jewels.
/// Produced by <c>giftMessageViewModel</c> in an <c>addChatItemAction</c>.
/// </summary>
/// <remarks>
/// YouTube Jewels is a virtual gifting system distinct from gift memberships
/// (<c>liveChatSponsorshipsGiftPurchaseAnnouncementRenderer</c>). Viewers spend
/// Jewels (purchased with real money) to send named gift items to the streamer.
/// </remarks>
public class GiftItem
{
    /// <summary>
    /// Unique identifier for this gift action.
    /// </summary>
    public required string Id { get; set; }

    /// <summary>
    /// The sender's @handle (e.g. <c>"@yaniescobar2170"</c>).
    /// </summary>
    public required string AuthorHandle { get; set; }

    /// <summary>
    /// The sender's channel id (<c>UC…</c>), from the gift's popup (<c>giftAttributionItemViewModel</c>) or its
    /// place in the ticker, which arrive with the gift; null when neither came in the same response.
    /// </summary>
    public string? AuthorChannelId { get; set; }

    /// <summary>
    /// The sender's profile picture, when provided by YouTube (~45% of gifts).
    /// </summary>
    public ImagePart? AuthorAvatar { get; set; }

    /// <summary>
    /// The description YouTube writes, e.g. <c>"sent Gold coin"</c>, or <c>"comboed x2 Gold coin for 20 Jewels"</c>
    /// for the same gift sent several times in a row.
    /// </summary>
    public required string Text { get; set; }

    /// <summary>
    /// The gift's name as YouTube shows it (e.g. <c>"Gold coin"</c>, <c>"Heart"</c>, <c>"Ramen"</c>), from the gift
    /// image's description or <see cref="Text"/>. Null when neither names it.
    /// </summary>
    public string? GiftItemName { get; set; }

    /// <summary>
    /// The Jewels spent, when YouTube states them: a combo names the total (<c>20</c> from
    /// <c>"comboed x2 Gold coin for 20 Jewels"</c>). A single gift's text does not name its price, so null.
    /// </summary>
    public int? JewelAmount { get; set; }

    /// <summary>
    /// How many of the gift were sent in a row, for a combo (<c>2</c> from <c>"comboed x2 Gold coin for 20 Jewels"</c>,
    /// or the popup's count); null for a single gift. A combo that grows after the gift arrived is reported by
    /// <see cref="Services.IYTLiveChat.GiftComboUpdated"/>: YouTube posts one chat message for the first gift and
    /// only raises the popup's count for each further tap on Combo.
    /// </summary>
    public int? ComboCount { get; set; }

    /// <summary>
    /// How long YouTube pins the gift to the ticker, for a gift that is pinned at all. The time grows with the gift's
    /// price, like a Super Chat's (observed 2026-12: 30 s from 100 Jewels, 60 s at 400, 2 min from 500, 1 h at
    /// 12,000, 3 h at 39,500); null for a gift that is not pinned.
    /// </summary>
    public TimeSpan? TickerDuration { get; set; }

    /// <summary>
    /// The gradient of the card YouTube shows a pinned gift on, as hex codes (observed 2026-12: <c>"A900FF"</c>,
    /// <c>"8689FC"</c>, <c>"A4A6FF"</c> for every gift); empty for a gift that is not pinned.
    /// </summary>
    public IReadOnlyList<string> BackgroundColors { get; set; } = [];

    /// <summary>
    /// Whether the gift plays its animation over the chat (<c>giftOverlayItemViewModel</c>), which YouTube does for
    /// some of the bigger gifts.
    /// </summary>
    public bool ShowsOverChat { get; set; }

    /// <summary>
    /// The gift's key from its image file (<c>"gold_coin"</c>, <c>"heart"</c>, <c>"sparkles"</c>, <c>"ramen_jp"</c>),
    /// the same in every interface language, where <see cref="GiftItemName"/> is translated. Null when the gift has
    /// no image.
    /// </summary>
    public string? GiftKey { get; set; }

    /// <summary>
    /// Client-side image name for the gift icon (e.g. <c>"GIFT"</c>).
    /// This is an internal YouTube client symbol identifier, not a URL.
    /// All gift types currently share the same generic icon; the specific
    /// item name is only available via <see cref="GiftItemName"/>.
    /// </summary>
    public string? GiftImageName { get; set; }

    /// <summary>
    /// ARGB color tint of the gift icon as a 6-digit uppercase hex string
    /// (e.g. <c>"FF0000"</c>), or <see langword="null"/> when absent.
    /// </summary>
    public string? GiftImageColor { get; set; }

    /// <summary>
    /// CDN image of the gift item from <c>giftMessageViewModel.giftImage</c>.
    /// Present on ~45% of gifts. Distinct from <see cref="GiftImageName"/> which is a
    /// client-side resource symbol identifier.
    /// </summary>
    public ImagePart? GiftImage { get; set; }
}
