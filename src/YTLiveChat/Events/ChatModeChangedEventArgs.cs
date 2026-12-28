namespace YTLiveChat.Events;

/// <summary>Who may write in the chat changed.</summary>
public sealed class ChatModeChangedEventArgs : EventArgs
{
    /// <summary>Gets the change.</summary>
    public required ChatModeChangeItem Change { get; init; }
}
