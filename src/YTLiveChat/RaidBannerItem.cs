namespace YTLiveChat;

/// <summary>
/// Another channel sent its viewers to this stream: "@handle and their viewers just joined. Say hello!".
/// </summary>
public sealed record RaidBannerItem : BannerItem
{
    /// <summary>Gets the handle of the other channel; empty when YouTube does not name it.</summary>
    public required string ChannelHandle { get; init; }

    /// <summary>Gets the other channel's profile picture.</summary>
    public ChatImage? ChannelPhoto { get; init; }

    /// <summary>Gets YouTube's sentence.</summary>
    public required IReadOnlyList<MessagePart> Message { get; init; }
}
