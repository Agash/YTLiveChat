namespace YTLiveChat.Wire;

internal sealed record PaidMessageRenderer : MessageRenderer
{
    public TextNode? Message { get; init; }

    public TextNode? PurchaseAmountText { get; init; }

    public long? HeaderBackgroundColor { get; init; }

    public long? HeaderTextColor { get; init; }

    public long? BodyBackgroundColor { get; init; }

    public long? BodyTextColor { get; init; }

    public long? AuthorNameTextColor { get; init; }

    public ButtonContainer? LeaderboardBadge { get; init; }

    public ReplyButton? ReplyButton { get; init; }
}
