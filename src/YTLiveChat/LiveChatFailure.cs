namespace YTLiveChat;

/// <summary>Why a stream's chat could not be opened.</summary>
public enum LiveChatFailure
{
    /// <summary>YouTube answered with something this library cannot read.</summary>
    UnexpectedAnswer,

    /// <summary>There is no channel with this handle or id.</summary>
    ChannelNotFound,

    /// <summary>The channel has no live or scheduled stream, or the video is not a live stream.</summary>
    NoStream,

    /// <summary>The stream is over.</summary>
    StreamEnded,

    /// <summary>The stream is for members of the channel.</summary>
    MembersOnly,

    /// <summary>YouTube asks for a sign-in, for example to confirm the viewer's age.</summary>
    SignInRequired,

    /// <summary>The chat is turned off for the stream.</summary>
    ChatDisabled,

    /// <summary>YouTube does not play the stream, for example in this country.</summary>
    Unplayable,

    /// <summary>The video does not exist, is private or was removed.</summary>
    VideoUnavailable,

    /// <summary>The video has no chat replay.</summary>
    NoReplay,
}
