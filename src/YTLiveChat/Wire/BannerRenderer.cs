namespace YTLiveChat.Wire;

internal sealed record BannerRenderer
{
    public string? ActionId { get; init; }

    public BannerHeader? Header { get; init; }

    public BannerContents? Contents { get; init; }
}
