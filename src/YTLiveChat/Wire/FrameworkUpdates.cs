namespace YTLiveChat.Wire;

internal sealed record FrameworkUpdates
{
    public EntityBatch? EntityBatchUpdate { get; init; }
}
