namespace YTLiveChat;

/// <summary>
/// An entry of a past stream's chat: a <see cref="YTLiveChat.ChatItem"/> or a gift, and where in the video it appears.
/// What was written before the stream started sits at zero.
/// </summary>
public sealed record ReplayChatItem
{
    /// <summary>Gets where in the video the entry appears.</summary>
    public required TimeSpan VideoOffset { get; init; }

    /// <summary>Gets the chat item, when the entry is one.</summary>
    public ChatItem? ChatItem { get; init; }

    /// <summary>Gets the gift, when the entry is one.</summary>
    public GiftItem? Gift { get; init; }
}
