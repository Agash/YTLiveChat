namespace YTLiveChat;

/// <summary>A message the channel's owner or a moderator pinned.</summary>
public sealed record PinnedMessageBannerItem : BannerItem
{
    /// <summary>Gets the message.</summary>
    public required ChatItem Item { get; init; }

    /// <summary>Gets YouTube's line above it: "Pinned by @handle".</summary>
    public string? PinnedBy { get; init; }
}
