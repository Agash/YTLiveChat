namespace YTLiveChat;

/// <summary>
/// An entry of the chat: a message, a Super Chat or Super Sticker (<see cref="Superchat"/>), or a membership event
/// (<see cref="MembershipDetails"/>).
/// </summary>
public sealed record ChatItem
{
    /// <summary>
    /// Gets the entry's id. A Super Chat or membership also pinned to the ticker arrives twice under the same id; see
    /// <see cref="IsTicker"/>.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>Gets when the entry was sent.</summary>
    public required DateTimeOffset Timestamp { get; init; }

    /// <summary>
    /// Gets who sent it. For given memberships that is the giver, for a received one the person who received it.
    /// </summary>
    public required Author Author { get; init; }

    /// <summary>
    /// Gets the message. A Super Chat's is the comment and may be empty; a membership event without a comment carries
    /// the text YouTube writes for it.
    /// </summary>
    public required IReadOnlyList<MessagePart> Message { get; init; }

    /// <summary>Gets the payment, for a Super Chat or Super Sticker.</summary>
    public Superchat? Superchat { get; init; }

    /// <summary>Gets the membership event, for an entry that is one.</summary>
    public MembershipDetails? MembershipDetails { get; init; }

    /// <summary>Gets the author's rank on the channel's viewer leaderboard, when the message shows it (1 for "#1").</summary>
    public int? ViewerLeaderboardRank { get; init; }

    /// <summary>
    /// Gets a value indicating whether the entry comes from the ticker above the chat. YouTube sends it there in
    /// addition to the chat, so count each <see cref="Id"/> once.
    /// </summary>
    public bool IsTicker { get; init; }
}
