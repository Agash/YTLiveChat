namespace YTLiveChat.Wire;

internal sealed record WatchNextResults
{
    public WatchResults? Results { get; init; }

    public ConversationBar? ConversationBar { get; init; }
}
