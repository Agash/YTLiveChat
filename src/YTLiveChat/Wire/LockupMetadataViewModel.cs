namespace YTLiveChat.Wire;

internal sealed record LockupMetadataViewModel
{
    public ContentText? Title { get; init; }

    public ContentMetadata? Metadata { get; init; }
}
