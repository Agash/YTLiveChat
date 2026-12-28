namespace YTLiveChat.Events;

/// <summary>A poll is over.</summary>
public sealed class PollClosedEventArgs : EventArgs
{
    /// <summary>Gets the poll's <see cref="PollItem.PollId"/>.</summary>
    public required string PollId { get; init; }

    /// <summary>
    /// Gets the poll with its final votes; null when it was opened before the chat was read and never updated since.
    /// </summary>
    public PollItem? FinalPoll { get; init; }
}
