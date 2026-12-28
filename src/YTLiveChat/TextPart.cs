namespace YTLiveChat;

/// <summary>Words of a text, with their own formatting.</summary>
public sealed record TextPart : MessagePart
{
    /// <summary>Gets the words.</summary>
    public required string Text { get; init; }

    /// <summary>Gets a value indicating whether they are bold.</summary>
    public bool Bold { get; init; }

    /// <summary>Gets a value indicating whether they are italic.</summary>
    public bool Italics { get; init; }

    /// <summary>
    /// Gets a value indicating whether they are subdued, such as the note under an AI-written chat summary.
    /// </summary>
    public bool IsDeemphasized { get; init; }

    /// <summary>Gets their own color as a six-digit hex code; null when they have none.</summary>
    public string? TextColor { get; init; }

    /// <summary>
    /// Gets where a link leads. YouTube shortens long addresses in <see cref="Text"/>, and links hashtags, handles and
    /// its own videos.
    /// </summary>
    public Uri? Url { get; init; }

    /// <summary>The words.</summary>
    /// <returns>The text.</returns>
    public override string ToString() => Text;
}
