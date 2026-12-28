namespace YTLiveChat.Events;

/// <summary>The followed channel has no stream; the client waits for the next one.</summary>
public sealed class WaitingForLivestreamEventArgs : EventArgs
{
    /// <summary>Gets the channel.</summary>
    public required LiveChatSource Source { get; init; }
}
