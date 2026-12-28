namespace YTLiveChat.Wire;

internal sealed record WidgetContent
{
    public GiftPopupViewModel? GiftAttributionItemViewModel { get; init; }

    public GiftOverlayViewModel? GiftOverlayItemViewModel { get; init; }

    public ElementRenderer? ElementRenderer { get; init; }
}
