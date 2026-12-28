namespace YTLiveChat.Wire;

internal sealed record MembershipRenderer : MessageRenderer
{
    public TextNode? HeaderPrimaryText { get; init; }

    public TextNode? HeaderSubtext { get; init; }

    public TextNode? Message { get; init; }
}
