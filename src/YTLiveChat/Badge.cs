namespace YTLiveChat;

/// <summary>The badge a member of the channel carries.</summary>
public sealed record Badge
{
    /// <summary>Gets the badge's label, which usually tells for how long: "Member (2 years)".</summary>
    public required string Label { get; init; }

    /// <summary>Gets the badge's image.</summary>
    public ChatImage? Thumbnail { get; init; }
}
