namespace YTLiveChat.Wire;

internal sealed record PlayerMicroformatRenderer
{
    public BroadcastDetails? LiveBroadcastDetails { get; init; }

    public ImageNode? Thumbnail { get; init; }

    public string? OwnerProfileUrl { get; init; }

    public string? Category { get; init; }

    public long? LikeCount { get; init; }

    public bool IsUnlisted { get; init; }
}
