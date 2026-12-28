namespace YTLiveChat;

/// <summary>Where a stream stands.</summary>
public enum StreamStatus
{
    /// <summary>It is broadcasting.</summary>
    Live,

    /// <summary>It is scheduled.</summary>
    Upcoming,

    /// <summary>It is over.</summary>
    Past,
}
