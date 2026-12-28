namespace YTLiveChat.Events;

/// <summary>A creator goal started, changed or ended.</summary>
public sealed class CreatorGoalReceivedEventArgs : EventArgs
{
    /// <summary>Gets the goal as it stands.</summary>
    public required CreatorGoalItem CreatorGoal { get; init; }
}
