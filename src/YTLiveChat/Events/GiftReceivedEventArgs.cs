namespace YTLiveChat.Events;

/// <summary>A gift paid with Jewels arrived.</summary>
public sealed class GiftReceivedEventArgs : EventArgs
{
    /// <summary>Gets the gift.</summary>
    public required GiftItem Gift { get; init; }
}
