namespace YTLiveChat;

/// <summary>A channel's profile, as its page shows it to someone not signed in.</summary>
public sealed record ChannelInfo
{
    /// <summary>Gets the channel's id (<c>UC...</c>).</summary>
    public required string ChannelId { get; init; }

    /// <summary>Gets the handle with its <c>@</c>.</summary>
    public string? Handle { get; init; }

    /// <summary>Gets the channel's name.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the full "About" text.</summary>
    public string? Description { get; init; }

    /// <summary>Gets the largest profile picture.</summary>
    public Uri? AvatarUrl { get; init; }

    /// <summary>Gets the largest banner.</summary>
    public Uri? BannerUrl { get; init; }

    /// <summary>
    /// Gets the subscribers as YouTube rounds them, to three digits (1,160,000 for "1.16M"), which is as exact as the
    /// YouTube Data API is; null when the channel hides them.
    /// </summary>
    public long? SubscriberCount { get; init; }

    /// <summary>Gets the subscribers as YouTube writes them: "1.16M subscribers".</summary>
    public string? SubscriberCountText { get; init; }

    /// <summary>Gets how many public videos the channel has.</summary>
    public long? VideoCount { get; init; }

    /// <summary>Gets a value indicating whether the name carries the verified check mark.</summary>
    public bool IsVerified { get; init; }

    /// <summary>Gets a value indicating whether the name carries the official artist badge.</summary>
    public bool IsOfficialArtist { get; init; }

    /// <summary>
    /// Gets a value indicating whether the channel offers memberships. YouTube shows their levels and prices only to
    /// someone signed in.
    /// </summary>
    public bool HasMemberships { get; init; }

    /// <summary>Gets the channel's keywords in one text, separated by spaces, quoted where one has several words.</summary>
    public string? Keywords { get; init; }

    /// <summary>Gets the first link under the name as it is written there, usually without its scheme.</summary>
    public string? Link { get; init; }
}
