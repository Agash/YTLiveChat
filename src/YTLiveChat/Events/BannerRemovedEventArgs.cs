namespace YTLiveChat.Events;

/// <summary>A banner was removed.</summary>
public sealed class BannerRemovedEventArgs : EventArgs
{
    /// <summary>Gets the banner's <see cref="BannerItem.ActionId"/>.</summary>
    public required string ActionId { get; init; }
}
