namespace YTLiveChat.Events;

/// <summary>An entry of the chat was replaced.</summary>
public sealed class ChatItemReplacedEventArgs : EventArgs
{
    /// <summary>Gets the <see cref="ChatItem.Id"/> of the entry that was replaced.</summary>
    public required string ItemId { get; init; }

    /// <summary>
    /// Gets the entry in its place; null when YouTube only puts a placeholder there, for a message it still checks.
    /// </summary>
    public ChatItem? Replacement { get; init; }
}
