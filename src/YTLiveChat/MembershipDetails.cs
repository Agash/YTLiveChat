namespace YTLiveChat;

/// <summary>A membership event: someone joined, upgraded, reached a milestone, gave memberships or received one.</summary>
public sealed record MembershipDetails
{
    /// <summary>Gets the kind of event.</summary>
    public required MembershipEventType EventType { get; init; }

    /// <summary>
    /// Gets the name of the membership level. YouTube tells it for a new, upgraded or milestone member; null when it
    /// does not.
    /// </summary>
    public string? LevelName { get; init; }

    /// <summary>Gets the badge's label ("New member", "Member (2 years)"), which tells for how long, not which level.</summary>
    public string? MembershipBadgeLabel { get; init; }

    /// <summary>Gets YouTube's headline: "Member for 6 months", "Sent 5 Example gift memberships".</summary>
    public string? HeaderPrimaryText { get; init; }

    /// <summary>Gets YouTube's second line: "Welcome to Example!", or the level's name for a milestone.</summary>
    public string? HeaderSubtext { get; init; }

    /// <summary>Gets for how many months the author has been a member, for a milestone.</summary>
    public int? MilestoneMonths { get; init; }

    /// <summary>Gets how many memberships were given, when the author gave them.</summary>
    public int? GiftCount { get; init; }

    /// <summary>Gets who gave the membership or memberships.</summary>
    public string? GifterUsername { get; init; }

    /// <summary>Gets who received a given membership.</summary>
    public string? RecipientUsername { get; init; }
}
