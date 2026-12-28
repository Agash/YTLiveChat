namespace YTLiveChat.Wire;

/// <summary>A notice of YouTube itself in chat.</summary>
internal sealed record EngagementRenderer
{
    public string? Id { get; init; }

    public long? TimestampUsec { get; init; }

    public Icon? Icon { get; init; }

    public TextNode? Message { get; init; }

    public ButtonContainer? ActionButton { get; init; }
}
