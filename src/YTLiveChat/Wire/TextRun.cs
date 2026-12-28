namespace YTLiveChat.Wire;

/// <summary>One run of a text: words, or an emoji.</summary>
internal sealed record TextRun
{
    public string? Text { get; init; }

    public bool Bold { get; init; }

    public bool Italics { get; init; }

    public bool Deemphasize { get; init; }

    public long? TextColor { get; init; }

    public NavigationEndpoint? NavigationEndpoint { get; init; }

    public Emoji? Emoji { get; init; }
}
