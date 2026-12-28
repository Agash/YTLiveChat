namespace YTLiveChat.Wire;

/// <summary>A text as InnerTube writes it: plain, or in runs with their own formatting.</summary>
internal sealed record TextNode
{
    public string? SimpleText { get; init; }

    public IReadOnlyList<TextRun>? Runs { get; init; }
}
