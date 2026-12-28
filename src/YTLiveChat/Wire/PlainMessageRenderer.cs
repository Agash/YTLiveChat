namespace YTLiveChat.Wire;

/// <summary>A text in place of something that is not there.</summary>
internal sealed record PlainMessageRenderer
{
    public TextNode? Text { get; init; }
}
