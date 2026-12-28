namespace YTLiveChat.Wire;

/// <summary>The data in a channel page.</summary>
internal sealed record ChannelPageData
{
    public ChannelMetadata? Metadata { get; init; }

    public ChannelHeader? Header { get; init; }
}
