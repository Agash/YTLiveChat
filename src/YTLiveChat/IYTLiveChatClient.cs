using YTLiveChat.Events;

namespace YTLiveChat;

/// <summary>
/// Reads the live chat of a YouTube stream without an account or API key, through the same requests YouTube's own
/// page makes. Events are raised one after another on the thread that reads the chat, so a handler that takes long
/// delays the rest; an exception a handler throws is logged and stops nothing.
/// </summary>
public interface IYTLiveChatClient : IDisposable, IAsyncDisposable
{
    /// <summary>A stream was found and its chat is about to be read.</summary>
    event EventHandler<InitialPageLoadedEventArgs>? InitialPageLoaded;

    /// <summary>
    /// The chat is no longer read: it was stopped, the stream ended or reading it failed. Raised once for every
    /// <see cref="Start"/>.
    /// </summary>
    event EventHandler<ChatStoppedEventArgs>? ChatStopped;

    /// <summary>
    /// Something failed. A request that fails is made again after a growing wait: <see cref="ChatRecovered"/> follows
    /// when one works, <see cref="ChatStopped"/> when five in a row did not.
    /// </summary>
    event EventHandler<ErrorOccurredEventArgs>? ErrorOccurred;

    /// <summary>The chat is read again after requests had failed.</summary>
    event EventHandler<ChatRecoveredEventArgs>? ChatRecovered;

    /// <summary>
    /// The stream is live: right after <see cref="InitialPageLoaded"/>, or later for a scheduled stream, whose chat is
    /// open before it starts and which is checked every <see cref="YTLiveChatOptions.LiveCheckInterval"/>.
    /// </summary>
    event EventHandler<LivestreamStartedEventArgs>? LivestreamStarted;

    /// <summary>
    /// A stream that raised <see cref="LivestreamStarted"/> ended. Stopping the client does not end the stream and
    /// does not raise this.
    /// </summary>
    event EventHandler<LivestreamEndedEventArgs>? LivestreamEnded;

    /// <summary>
    /// The followed channel (<see cref="YTLiveChatOptions.FollowChannel"/>) has a stream whose chat cannot be read, for
    /// example one for members only. Raised once per stream; the client goes on looking for another.
    /// </summary>
    event EventHandler<LivestreamInaccessibleEventArgs>? LivestreamInaccessible;

    /// <summary>
    /// The followed channel (<see cref="YTLiveChatOptions.FollowChannel"/>) has no stream, and the client waits for
    /// one. Raised once until the next stream is found.
    /// </summary>
    event EventHandler<WaitingForLivestreamEventArgs>? WaitingForLivestream;

    /// <summary>A message, Super Chat, Super Sticker or membership event arrived.</summary>
    event EventHandler<ChatReceivedEventArgs>? ChatReceived;

    /// <summary>An entry was removed from the chat.</summary>
    event EventHandler<ChatItemDeletedEventArgs>? ChatItemDeleted;

    /// <summary>Everything one person wrote was removed from the chat.</summary>
    event EventHandler<ChatItemsDeletedByAuthorEventArgs>? ChatItemsDeletedByAuthor;

    /// <summary>An entry was replaced, usually by YouTube holding a message back or letting it through.</summary>
    event EventHandler<ChatItemReplacedEventArgs>? ChatItemReplaced;

    /// <summary>A gift paid with Jewels arrived.</summary>
    event EventHandler<GiftReceivedEventArgs>? GiftReceived;

    /// <summary>
    /// The sender of a gift sent it again. YouTube posts no further message for it; the event carries the new total.
    /// </summary>
    event EventHandler<GiftComboUpdatedEventArgs>? GiftComboUpdated;

    /// <summary>A poll opened (<see cref="PollItem.IsNew"/>) or its votes changed.</summary>
    event EventHandler<PollUpdatedEventArgs>? PollUpdated;

    /// <summary>
    /// A poll is over. YouTube also posts the result as text, which arrives as
    /// <see cref="EngagementMessageReceived"/>.
    /// </summary>
    event EventHandler<PollClosedEventArgs>? PollClosed;

    /// <summary>A banner appeared at the top of the chat: a pinned message, a raid, a redirect and others.</summary>
    event EventHandler<BannerAddedEventArgs>? BannerAdded;

    /// <summary>A banner was removed.</summary>
    event EventHandler<BannerRemovedEventArgs>? BannerRemoved;

    /// <summary>YouTube showed a notice of its own in the chat.</summary>
    event EventHandler<EngagementMessageReceivedEventArgs>? EngagementMessageReceived;

    /// <summary>Who may write in the chat changed.</summary>
    event EventHandler<ChatModeChangedEventArgs>? ChatModeChanged;

    /// <summary>A creator goal started, changed or ended.</summary>
    event EventHandler<CreatorGoalReceivedEventArgs>? CreatorGoalReceived;

    /// <summary>Viewers sent reactions, the hearts and emoji over the player.</summary>
    event EventHandler<ReactionsReceivedEventArgs>? ReactionsReceived;

    /// <summary>The number of replies to a Super Chat changed.</summary>
    event EventHandler<ReplyCountReceivedEventArgs>? ReplyCountReceived;

    /// <summary>
    /// What the watch page shows around the stream changed: viewers, title, description, date line and likes. Read
    /// beside the chat as often as YouTube asks for (every five seconds while live), and only while someone listens.
    /// </summary>
    event EventHandler<StreamMetadataUpdatedEventArgs>? StreamMetadataUpdated;

    /// <summary>YouTube sent a change of the chat, of a kind this library knows or not.</summary>
    event EventHandler<RawActionReceivedEventArgs>? RawActionReceived;

    /// <summary>The state YouTube keeps beside the chat changed, of a kind this library knows or not.</summary>
    event EventHandler<EntityMutationReceivedEventArgs>? EntityMutationReceived;

    /// <summary>
    /// Starts reading a chat in the background; events tell how it goes. A chat that is being read is stopped first.
    /// </summary>
    /// <param name="source">The channel or video.</param>
    void Start(LiveChatSource source);

    /// <summary>
    /// Stops reading without waiting for it: <see cref="ChatStopped"/> follows once the last events are out.
    /// </summary>
    void Stop();

    /// <summary>
    /// Stops reading and waits until the last events are out. From an event handler use <see cref="Stop"/>, as the
    /// handler itself holds up the end.
    /// </summary>
    /// <returns>A task that ends when nothing more is raised.</returns>
    Task StopAsync();

    /// <summary>
    /// Reads a chat as a sequence. It ends when the stream does; what makes reading fail for good is thrown. The other
    /// events are raised as usual, and leaving the loop stops the chat.
    /// </summary>
    /// <param name="source">The channel or video.</param>
    /// <param name="cancellationToken">Ends the sequence with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>The chat items as they arrive.</returns>
    IAsyncEnumerable<ChatItem> StreamChatItemsAsync(
        LiveChatSource source,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Reads a chat as a sequence of everything YouTube sends, known or not; see <see cref="StreamChatItemsAsync"/>.
    /// </summary>
    /// <param name="source">The channel or video.</param>
    /// <param name="cancellationToken">Ends the sequence with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>The changes as they arrive.</returns>
    IAsyncEnumerable<RawActionReceivedEventArgs> StreamRawActionsAsync(
        LiveChatSource source,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Reads the chat of a stream that is over: messages, Super Chats, stickers, memberships and gifts. Deleted
    /// messages are missing, and polls, goals and other passing state are not kept by YouTube.
    /// </summary>
    /// <param name="videoId">The video's id.</param>
    /// <param name="from">Where in the video to start; the beginning when null.</param>
    /// <param name="cancellationToken">Ends the sequence with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>The entries in the order of the video.</returns>
    /// <exception cref="LiveChatException">The video has no chat replay.</exception>
    IAsyncEnumerable<ReplayChatItem> StreamChatReplayAsync(
        string videoId,
        TimeSpan? from = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Reads everything the watch page tells about a stream: title, state, times, viewers, views, likes, category, tags
    /// and whether its chat can be read. The page has over a megabyte; to follow the numbers, use
    /// <see cref="GetStreamMetadataAsync"/> or <see cref="StreamMetadataUpdated"/>.
    /// </summary>
    /// <param name="source">The video, or a channel for its current or next stream.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The details, or null when the channel has no stream.</returns>
    /// <exception cref="LiveChatException">The video or channel does not exist, or YouTube does not show it.</exception>
    Task<StreamDetails?> GetStreamDetailsAsync(
        LiveChatSource source,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Reads a stream's viewers, likes, title, description and date line in one small request, which can be repeated.
    /// </summary>
    /// <param name="videoId">The video's id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>What YouTube shows now.</returns>
    Task<StreamMetadataItem> GetStreamMetadataAsync(
        string videoId,
        CancellationToken cancellationToken = default
    );

    /// <summary>Reads a channel's profile from its page.</summary>
    /// <param name="channel">The channel, by handle or id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The profile, or null when the page has none, for example for a removed channel.</returns>
    Task<ChannelInfo?> GetChannelInfoAsync(
        LiveChatSource channel,
        CancellationToken cancellationToken = default
    );

    /// <summary>Reads the live, scheduled and latest past streams on a channel's streams tab.</summary>
    /// <param name="channel">The channel, by handle or id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The streams in the tab's order.</returns>
    /// <exception cref="LiveChatException">The channel does not exist.</exception>
    Task<IReadOnlyList<StreamInfo>> GetStreamsAsync(
        LiveChatSource channel,
        CancellationToken cancellationToken = default
    );
}
