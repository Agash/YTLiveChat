namespace YTLiveChat;

/// <summary>The kind of a membership event.</summary>
public enum MembershipEventType
{
    /// <summary>A kind this version does not recognize.</summary>
    Unknown,

    /// <summary>Someone became a member.</summary>
    New,

    /// <summary>A member shared for how long they have been one.</summary>
    Milestone,

    /// <summary>Someone gave memberships to the chat; the author is the giver.</summary>
    GiftPurchase,

    /// <summary>Someone received a given membership; the author is the one who received it.</summary>
    GiftRedemption,

    /// <summary>A member moved to a higher level.</summary>
    Upgraded,
}
