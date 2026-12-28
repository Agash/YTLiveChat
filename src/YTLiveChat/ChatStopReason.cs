namespace YTLiveChat;

/// <summary>Why a chat is no longer read.</summary>
public enum ChatStopReason
{
    /// <summary>The caller stopped it, started another one or disposed the client.</summary>
    Stopped,

    /// <summary>The stream ended or closed its chat.</summary>
    StreamEnded,

    /// <summary>It could not be opened, or reading it kept failing.</summary>
    Failed,
}
