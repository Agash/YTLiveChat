namespace YTLiveChat.Wire;

internal sealed record MetadataPart
{
    public string? AccessibilityLabel { get; init; }

    public ContentText? Text { get; init; }
}
