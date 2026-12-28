namespace YTLiveChat.Wire;

internal sealed record MetadataRow
{
    public IReadOnlyList<MetadataPart>? MetadataParts { get; init; }
}
