namespace YTLiveChat.Wire;

internal sealed record ContinuationContents
{
    public ChatContinuation? LiveChatContinuation { get; init; }

    public FrameworkUpdates? FrameworkUpdates { get; init; }
}
