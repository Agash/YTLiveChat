namespace YTLiveChat.Events;

/// <summary>An entry was removed from the chat.</summary>
public sealed class ChatItemDeletedEventArgs : EventArgs
{
    /// <summary>Gets the entry's <see cref="ChatItem.Id"/>.</summary>
    public required string ItemId { get; init; }
}
