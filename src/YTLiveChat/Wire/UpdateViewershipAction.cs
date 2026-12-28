namespace YTLiveChat.Wire;

internal sealed record UpdateViewershipAction
{
    public ViewCountContainer? ViewCount { get; init; }
}
