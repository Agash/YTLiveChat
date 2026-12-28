namespace YTLiveChat.Wire;

internal sealed record ContentMetadataViewModel
{
    public IReadOnlyList<MetadataRow>? MetadataRows { get; init; }
}
