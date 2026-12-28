namespace YTLiveChat.Events;

/// <summary>A banner appeared at the top of the chat.</summary>
public sealed class BannerAddedEventArgs : EventArgs
{
    /// <summary>Gets the banner; its type tells what it is.</summary>
    public required BannerItem Banner { get; init; }
}
