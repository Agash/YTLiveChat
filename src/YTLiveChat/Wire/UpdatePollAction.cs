namespace YTLiveChat.Wire;

internal sealed record UpdatePollAction
{
    public PollContainer? PollToUpdate { get; init; }
}
