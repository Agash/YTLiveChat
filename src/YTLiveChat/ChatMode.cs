namespace YTLiveChat;

/// <summary>Who may write in the chat.</summary>
public enum ChatMode
{
    /// <summary>A mode this version does not recognize; see <see cref="ChatModeChangeItem.IconType"/>.</summary>
    Unknown,

    /// <summary>Everyone, again.</summary>
    Open,

    /// <summary>Only subscribers, of at least the time the notice names.</summary>
    SubscribersOnly,

    /// <summary>Only the people the channel's owner chose ("live commentary").</summary>
    LiveCommentary,
}
