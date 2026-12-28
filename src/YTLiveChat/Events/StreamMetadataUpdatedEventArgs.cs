namespace YTLiveChat.Events;

/// <summary>What the watch page shows around the stream changed.</summary>
public sealed class StreamMetadataUpdatedEventArgs : EventArgs
{
    /// <summary>Gets the update.</summary>
    public required StreamMetadataItem Metadata { get; init; }
}
