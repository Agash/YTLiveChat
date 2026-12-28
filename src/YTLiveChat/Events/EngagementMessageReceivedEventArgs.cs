namespace YTLiveChat.Events;

/// <summary>YouTube showed a notice of its own in the chat.</summary>
public sealed class EngagementMessageReceivedEventArgs : EventArgs
{
    /// <summary>Gets the notice.</summary>
    public required EngagementItem Engagement { get; init; }
}
