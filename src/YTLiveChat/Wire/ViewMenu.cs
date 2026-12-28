namespace YTLiveChat.Wire;

internal sealed record ViewMenu
{
    public IReadOnlyList<ViewMenuItem>? SubMenuItems { get; init; }
}
