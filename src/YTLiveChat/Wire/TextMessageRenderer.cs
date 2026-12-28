namespace YTLiveChat.Wire;

internal sealed record TextMessageRenderer : MessageRenderer
{
    public TextNode? Message { get; init; }

    public IReadOnlyList<ButtonContainer>? BeforeContentButtons { get; init; }
}
