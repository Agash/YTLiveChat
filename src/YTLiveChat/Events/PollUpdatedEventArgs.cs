namespace YTLiveChat.Events;

/// <summary>A poll opened or its votes changed.</summary>
public sealed class PollUpdatedEventArgs : EventArgs
{
    /// <summary>Gets the poll as it stands.</summary>
    public required PollItem Poll { get; init; }
}
