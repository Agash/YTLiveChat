namespace YTLiveChat.Wire;

/// <summary>The answer to updated_metadata: what the watch page shows around the stream.</summary>
internal sealed record MetadataResponse
{
    public IReadOnlyList<MetadataAction>? Actions { get; init; }

    public FrameworkUpdates? FrameworkUpdates { get; init; }

    public ContinuationNode? Continuation { get; init; }
}
