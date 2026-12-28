namespace YTLiveChat;

/// <summary>Who wrote a message, paid, joined or gave a gift.</summary>
public sealed record Author
{
    /// <summary>Gets the name shown in chat, which is usually the handle.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the channel's id (<c>UC...</c>); empty when YouTube does not name it.</summary>
    public required string ChannelId { get; init; }

    /// <summary>Gets the channel's handle with its <c>@</c>, when YouTube names it.</summary>
    public string? Handle { get; init; }

    /// <summary>Gets the profile picture.</summary>
    public ChatImage? Thumbnail { get; init; }

    /// <summary>Gets the membership badge, for a member of the channel.</summary>
    public Badge? Badge { get; init; }

    /// <summary>Gets a value indicating whether the author owns the channel the chat belongs to.</summary>
    public bool IsOwner { get; init; }

    /// <summary>Gets a value indicating whether the author moderates the chat.</summary>
    public bool IsModerator { get; init; }

    /// <summary>Gets a value indicating whether YouTube verified the author's channel.</summary>
    public bool IsVerified { get; init; }

    /// <summary>
    /// Gets a value indicating whether the author is a member of the channel: they carry its badge or just became one.
    /// </summary>
    public bool IsMember { get; init; }
}
