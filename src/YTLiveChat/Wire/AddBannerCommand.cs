namespace YTLiveChat.Wire;

internal sealed record AddBannerCommand
{
    public BannerContainer? BannerRenderer { get; init; }
}
