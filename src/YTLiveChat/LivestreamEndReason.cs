namespace YTLiveChat;

/// <summary>Why a stream counts as ended.</summary>
public enum LivestreamEndReason
{
    /// <summary>Its chat closed.</summary>
    ChatClosed,

    /// <summary>Its chat could not be read any more, so nothing more is known about it.</summary>
    ChatFailed,

    /// <summary>The channel went live with another stream.</summary>
    AnotherStreamStarted,
}
