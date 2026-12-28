namespace YTLiveChat;

/// <summary>
/// A gift a viewer sent with Jewels, YouTube's paid currency. Given memberships are <see cref="ChatItem"/>s instead.
/// </summary>
public sealed record GiftItem
{
    /// <summary>Gets the gift's id.</summary>
    public required string Id { get; init; }

    /// <summary>Gets the sender's handle with its <c>@</c>.</summary>
    public required string AuthorHandle { get; init; }

    /// <summary>
    /// Gets the sender's channel id, from the gift's popup or its place in the ticker; null when neither came with it.
    /// </summary>
    public string? AuthorChannelId { get; init; }

    /// <summary>Gets the sender's profile picture, for the gifts YouTube sends it with.</summary>
    public ChatImage? AuthorAvatar { get; init; }

    /// <summary>
    /// Gets YouTube's sentence: "sent Gold coin", or "comboed x2 Gold coin for 20 Jewels" for one sent several times.
    /// </summary>
    public required string Text { get; init; }

    /// <summary>Gets the gift's name in English ("Gold coin", "Ramen"); null when YouTube does not name it.</summary>
    public string? GiftItemName { get; init; }

    /// <summary>
    /// Gets the gift's key from its image file (<c>gold_coin</c>, <c>ramen_jp</c>), which stays the same whatever the
    /// gift is called; null when it has no image.
    /// </summary>
    public string? GiftKey { get; init; }

    /// <summary>
    /// Gets the Jewels spent, when YouTube tells them: a combo names its total. A single gift does not name its price.
    /// </summary>
    public int? JewelAmount { get; init; }

    /// <summary>
    /// Gets how many of the gift were sent in a row, for a combo; null for a single one. A combo that grows after the
    /// gift arrived raises <see cref="IYTLiveChatClient.GiftComboUpdated"/>: YouTube posts one message for the first
    /// gift and only raises the popup's count for each further one.
    /// </summary>
    public int? ComboCount { get; init; }

    /// <summary>
    /// Gets how long YouTube pins the gift above the chat; null for one it does not pin. The time grows with the price
    /// (observed 2026-12: 30 s from 100 Jewels, 60 s at 400, 2 min from 500, 1 h at 12,000, 3 h at 39,500).
    /// </summary>
    public TimeSpan? TickerDuration { get; init; }

    /// <summary>
    /// Gets the gradient of a pinned gift's card, as six-digit hex codes; empty for one that is not pinned.
    /// </summary>
    public IReadOnlyList<string> BackgroundColors { get; init; } = [];

    /// <summary>
    /// Gets a value indicating whether the gift plays its animation over the chat, as some of the bigger ones do.
    /// </summary>
    public bool ShowsOverChat { get; init; }

    /// <summary>Gets the gift's image, for the gifts YouTube sends it with.</summary>
    public ChatImage? GiftImage { get; init; }

    /// <summary>
    /// Gets the name of the icon YouTube's own client draws beside the text (<c>GIFT</c>), the same for every gift.
    /// </summary>
    public string? GiftImageName { get; init; }

    /// <summary>Gets the color of that icon as a six-digit hex code.</summary>
    public string? GiftImageColor { get; init; }
}
