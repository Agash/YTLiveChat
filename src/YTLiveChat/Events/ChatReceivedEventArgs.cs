namespace YTLiveChat.Events;

/// <summary>A message, Super Chat, Super Sticker or membership event arrived.</summary>
public sealed class ChatReceivedEventArgs : EventArgs
{
    /// <summary>Gets the entry.</summary>
    public required ChatItem ChatItem { get; init; }
}
