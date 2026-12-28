namespace YTLiveChat.Wire;

internal sealed record ChatSummaryRenderer
{
    public string? LiveChatSummaryId { get; init; }

    public TextNode? ChatSummary { get; init; }
}
