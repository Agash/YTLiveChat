namespace YTLiveChat.Wire;

internal sealed record EntityBatch
{
    public IReadOnlyList<MutationNode>? Mutations { get; init; }
}
