namespace YTLiveChat;

/// <summary>The notice in chat that its mode changed.</summary>
public sealed record ChatModeChangeItem
{
    /// <summary>Gets the notice's id.</summary>
    public required string Id { get; init; }

    /// <summary>Gets when the mode changed.</summary>
    public required DateTimeOffset Timestamp { get; init; }

    /// <summary>Gets the mode, which the notice's icon tells.</summary>
    public required ChatMode Mode { get; init; }

    /// <summary>Gets the icon as sent.</summary>
    public string? IconType { get; init; }

    /// <summary>Gets the notice: "@handle turned on subscribers-only mode".</summary>
    public required IReadOnlyList<MessagePart> Text { get; init; }

    /// <summary>
    /// Gets the explanation: "Only channel subscribers of 5 minutes or longer can send messages".
    /// </summary>
    public required IReadOnlyList<MessagePart> Subtext { get; init; }
}
