namespace YTLiveChat.Wire;

internal sealed record ModeChangeRenderer
{
    public string? Id { get; init; }

    public long? TimestampUsec { get; init; }

    public Icon? Icon { get; init; }

    public TextNode? Text { get; init; }

    public TextNode? Subtext { get; init; }
}
