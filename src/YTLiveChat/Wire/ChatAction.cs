namespace YTLiveChat.Wire;

/// <summary>One change of the chat; one property is set, the one that names its kind.</summary>
internal sealed record ChatAction
{
    public AddItemAction? AddChatItemAction { get; init; }

    public AddTickerItemAction? AddLiveChatTickerItemAction { get; init; }

    public RemoveItemAction? RemoveChatItemAction { get; init; }

    public ReplaceItemAction? ReplaceChatItemAction { get; init; }

    public RemoveByAuthorAction? RemoveChatItemByAuthorAction { get; init; }

    public RemoveByAuthorAction? MarkChatItemsByAuthorAsDeletedAction { get; init; }

    public UpdatePollAction? UpdateLiveChatPollAction { get; init; }

    public ShowPanelAction? ShowLiveChatActionPanelAction { get; init; }

    public ClosePanelAction? CloseLiveChatActionPanelAction { get; init; }

    public AddBannerCommand? AddBannerToLiveChatCommand { get; init; }

    public RemoveBannerCommand? RemoveBannerForLiveChatCommand { get; init; }

    public WidgetAction? AddInteractivityWidgetAction { get; init; }

    public WidgetAction? UpdateOrAddInteractivityWidgetAction { get; init; }

    public ReplayItemAction? ReplayChatItemAction { get; init; }
}
