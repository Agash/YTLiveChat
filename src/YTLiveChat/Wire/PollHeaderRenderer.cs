namespace YTLiveChat.Wire;

internal sealed record PollHeaderRenderer
{
    public TextNode? PollQuestion { get; init; }

    public TextNode? MetadataText { get; init; }

    public string? LiveChatPollType { get; init; }
}
