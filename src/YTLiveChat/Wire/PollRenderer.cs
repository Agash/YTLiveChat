namespace YTLiveChat.Wire;

internal sealed record PollRenderer
{
    public string? LiveChatPollId { get; init; }

    public IReadOnlyList<PollChoiceNode>? Choices { get; init; }

    public PollHeader? Header { get; init; }
}
