namespace YTLiveChat;

/// <summary>A goal the creator set, such as "10 Super Chats", as it stands after an update.</summary>
public sealed record CreatorGoalItem
{
    /// <summary>Gets the goal's id, the same in every update.</summary>
    public required string GoalId { get; init; }

    /// <summary>Gets the key YouTube updates the goal under.</summary>
    public required string EntityKey { get; init; }

    /// <summary>Gets where the goal stands.</summary>
    public required CreatorGoalState State { get; init; }

    /// <summary>Gets the state as sent, for example <c>CREATOR_GOAL_STATE_ACTIVE</c>.</summary>
    public string? RawState { get; init; }

    /// <summary>Gets how much counts towards the goal so far, such as Super Chats.</summary>
    public long CurrentCount { get; init; }

    /// <summary>Gets how much the goal needs.</summary>
    public long TargetCount { get; init; }

    /// <summary>Gets when the goal's time is up, if it has a limit.</summary>
    public DateTimeOffset? EndsAt { get; init; }

    /// <summary>Gets what the creator wrote about the goal.</summary>
    public string? Description { get; init; }

    /// <summary>Gets YouTube's text for the target: "10 Super Chats".</summary>
    public string? TargetText { get; init; }

    /// <summary>Gets a value indicating whether the goal counts experience points instead of Super Chats.</summary>
    public bool IsXpGoal { get; init; }
}
