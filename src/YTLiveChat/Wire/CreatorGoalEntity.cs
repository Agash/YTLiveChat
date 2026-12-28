namespace YTLiveChat.Wire;

internal sealed record CreatorGoalEntity
{
    public string? GoalId { get; init; }

    public string? CreatorGoalState { get; init; }

    public long CurrentGoalCount { get; init; }

    public long TotalGoalCount { get; init; }

    public long? EndTimestampMs { get; init; }

    public ContentText? GoalDescription { get; init; }

    public ContentText? GoalTargetText { get; init; }

    public bool IsXpGoal { get; init; }
}
