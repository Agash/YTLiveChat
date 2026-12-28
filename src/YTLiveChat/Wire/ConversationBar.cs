namespace YTLiveChat.Wire;

internal sealed record ConversationBar
{
    public PageChatRenderer? LiveChatRenderer { get; init; }

    public ConversationBarRenderer? ConversationBarRenderer { get; init; }
}
