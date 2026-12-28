namespace YTLiveChat.Events;

/// <summary>Everything one person wrote was removed from the chat.</summary>
public sealed class ChatItemsDeletedByAuthorEventArgs : EventArgs
{
    /// <summary>Gets the person's <see cref="Author.ChannelId"/>.</summary>
    public required string ChannelId { get; init; }
}
