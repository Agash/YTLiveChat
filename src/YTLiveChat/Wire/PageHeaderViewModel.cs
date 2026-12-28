namespace YTLiveChat.Wire;

internal sealed record PageHeaderViewModel
{
    public PageTitle? Title { get; init; }

    public ContentMetadata? Metadata { get; init; }

    public HeaderImage? Image { get; init; }

    public HeaderBanner? Banner { get; init; }

    public HeaderAttribution? Attribution { get; init; }
}
