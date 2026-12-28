namespace YTLiveChat.Wire;

internal sealed record PageChatRenderer
{
    public IReadOnlyList<ContinuationNode>? Continuations { get; init; }

    public bool IsReplay { get; init; }
}
