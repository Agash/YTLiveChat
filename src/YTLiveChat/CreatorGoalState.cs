namespace YTLiveChat;

/// <summary>Where a creator goal stands.</summary>
public enum CreatorGoalState
{
    /// <summary>A state this version does not recognize; see <see cref="CreatorGoalItem.RawState"/>.</summary>
    Unknown,

    /// <summary>It is running.</summary>
    Active,

    /// <summary>It was reached.</summary>
    Achieved,

    /// <summary>Its time ran out before it was reached.</summary>
    NotAchieved,
}
