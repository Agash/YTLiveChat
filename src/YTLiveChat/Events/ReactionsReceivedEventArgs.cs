namespace YTLiveChat.Events;

/// <summary>Viewers sent reactions.</summary>
public sealed class ReactionsReceivedEventArgs : EventArgs
{
    /// <summary>Gets the reactions, per stretch of time.</summary>
    public required ReactionsItem Reactions { get; init; }
}
