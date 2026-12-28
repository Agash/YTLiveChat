namespace YTLiveChat.Wire;

internal sealed record RemoveBannerCommand
{
    public string? TargetActionId { get; init; }
}
