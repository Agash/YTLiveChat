namespace YTLiveChat.Wire;

internal sealed record BroadcastDetails
{
    public bool? IsLiveNow { get; init; }

    public DateTimeOffset? StartTimestamp { get; init; }

    public DateTimeOffset? EndTimestamp { get; init; }
}
