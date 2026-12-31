namespace YTLiveChat.Reading;

/// <summary>What a watch page tells about a stream and its chat.</summary>
internal sealed record WatchPage
{
    /// <summary>Gets the video's id.</summary>
    public required string VideoId { get; init; }

    /// <summary>Gets the id of the channel the video is on.</summary>
    public string? ChannelId { get; init; }

    /// <summary>Gets what YouTube's requests need to name.</summary>
    public required InnertubeSettings Settings { get; init; }

    /// <summary>Gets the token the chat is read with.</summary>
    public required string Continuation { get; init; }

    /// <summary>Gets a value indicating whether the chat is the replay of a stream that is over.</summary>
    public bool IsReplay { get; init; }

    /// <summary>Gets a value indicating whether the stream is live, as opposed to scheduled or over.</summary>
    public bool IsBroadcasting { get; init; }

    /// <summary>Gets when the live stream went live; null when the page does not tell.</summary>
    public DateTimeOffset? StartedAt { get; init; }

    /// <summary>Reads a page.</summary>
    /// <param name="page">The page's HTML.</param>
    /// <param name="requestedVideo">The video that was asked for, if it was one.</param>
    /// <returns>The page; it always has a chat.</returns>
    /// <exception cref="LiveChatException">The page has no chat that can be read.</exception>
    public static WatchPage Read(ReadOnlySpan<byte> page, string? requestedVideo)
    {
        WatchDocument document = WatchDocument.Read(page, requestedVideo)
            ?? throw new LiveChatException(
                LiveChatFailure.NoStream,
                "The channel has no live or scheduled stream."
            );
        if (
            document.Chat
            is not {
                Continuations: [{ ReloadContinuationData.Continuation: { } continuation }, ..]
            } chat
        )
        {
            throw document.WhyNoChat(page);
        }

        return new WatchPage
        {
            VideoId = document.VideoId,
            ChannelId = document.Owner?.NavigationEndpoint?.BrowseEndpoint?.BrowseId,
            Settings = new InnertubeSettings(
                PageContent.Setting(page, "INNERTUBE_API_KEY"u8)
                    ?? throw Missing("API key", document.VideoId),
                PageContent.Setting(page, "INNERTUBE_CONTEXT_CLIENT_VERSION"u8)
                    ?? throw Missing("client version", document.VideoId)
            ),
            Continuation = continuation,
            IsReplay = chat.IsReplay,
            IsBroadcasting =
                !chat.IsReplay
                && (
                    LiveState.IsBroadcasting(document.Player)
                    ?? LiveState.IsBroadcasting(document.PrimaryInfo)
                ),
            StartedAt = LiveState.StartedAt(document.Player),
        };
    }

    private static LiveChatException Missing(string what, string video) =>
        new(LiveChatFailure.UnexpectedAnswer, $"YouTube's page names no {what}.", video);
}
