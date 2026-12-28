namespace YTLiveChat.Wire;

internal sealed record PaidStickerRenderer : MessageRenderer
{
    public ImageNode? Sticker { get; init; }

    public TextNode? PurchaseAmountText { get; init; }

    public long? BackgroundColor { get; init; }

    public long? AuthorNameTextColor { get; init; }

    public BackgroundGradient? BackgroundGradient { get; init; }
}
