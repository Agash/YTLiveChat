namespace YTLiveChat.Events;

/// <summary>The state YouTube keeps beside the chat changed.</summary>
public sealed class EntityMutationReceivedEventArgs : EventArgs
{
    /// <summary>Gets the change as sent.</summary>
    public required EntityMutation Mutation { get; init; }
}
