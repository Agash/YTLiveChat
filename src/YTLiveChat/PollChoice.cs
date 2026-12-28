namespace YTLiveChat;

/// <summary>A choice of a poll.</summary>
public sealed record PollChoice
{
    /// <summary>Gets the choice's text.</summary>
    public required IReadOnlyList<MessagePart> Text { get; init; }

    /// <summary>Gets the share of the votes, from 0 to 1.</summary>
    public double VoteRatio { get; init; }
}
