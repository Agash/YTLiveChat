namespace YTLiveChat.Wire;

internal sealed record PollChoiceNode
{
    public TextNode? Text { get; init; }

    public bool Selected { get; init; }

    public double VoteRatio { get; init; }
}
