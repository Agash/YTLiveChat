namespace YTLiveChat;

/// <summary>A notice of YouTube itself between the messages.</summary>
public sealed record EngagementItem
{
    /// <summary>Gets the notice's id.</summary>
    public required string Id { get; init; }

    /// <summary>Gets when it was shown.</summary>
    public required DateTimeOffset Timestamp { get; init; }

    /// <summary>Gets what it is about.</summary>
    public required EngagementMessageType MessageType { get; init; }

    /// <summary>Gets the text.</summary>
    public required IReadOnlyList<MessagePart> Message { get; init; }

    /// <summary>Gets the page behind "Learn more".</summary>
    public Uri? LearnMoreUrl { get; init; }
}
