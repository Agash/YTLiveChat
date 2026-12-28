namespace YTLiveChat;

/// <summary>How a <see cref="YTLiveChatClient"/> reads YouTube.</summary>
public sealed class YTLiveChatOptions
{
    /// <summary>Gets or sets the address of YouTube.</summary>
    public Uri BaseAddress { get; set; } = new("https://www.youtube.com");

    /// <summary>Gets or sets the wait between two chat requests while the chat is active: the fastest it is read.</summary>
    public TimeSpan RequestInterval { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Gets or sets the longest wait between two chat requests while the chat is quiet. Each answer that brings nothing
    /// stretches the wait by half, from <see cref="RequestInterval"/> up to this and never past the time YouTube names;
    /// the first answer that brings anything goes back to <see cref="RequestInterval"/>.
    /// </summary>
    public TimeSpan IdleRequestInterval { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Gets or sets which view of the chat is read. <see cref="ChatView.AllMessages"/> has every message;
    /// <see cref="ChatView.TopChat"/> hides what YouTube considers potential spam.
    /// </summary>
    public ChatView ChatView { get; set; } = ChatView.AllMessages;

    /// <summary>
    /// Gets or sets a value indicating whether a channel is followed from stream to stream: the client waits for the
    /// next one when a stream ends, and also when there is none yet. A single video is never followed further.
    /// </summary>
    public bool FollowChannel { get; set; }

    /// <summary>
    /// Gets or sets how often a stream is checked for being live: a scheduled one waiting to start, and the channel
    /// between two streams when <see cref="FollowChannel"/> is on.
    /// </summary>
    public TimeSpan LiveCheckInterval { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Gets or sets a value indicating whether only a stream that is broadcasting is picked from a channel, so a
    /// waiting room or a permanent free chat room is passed over. A video named directly is always read.
    /// </summary>
    public bool OnlyBroadcastingStreams { get; set; }

    /// <summary>
    /// Gets the video ids never picked from a channel, such as a permanent free chat room. A video named directly is
    /// always read.
    /// </summary>
    public IList<string> IgnoredVideoIds { get; init; } = [];

    /// <summary>
    /// Gets or sets a file every chat action is appended to as YouTube sent it, one JSON object per line; null writes
    /// none.
    /// </summary>
    public string? RawActionLogPath { get; set; }
}
