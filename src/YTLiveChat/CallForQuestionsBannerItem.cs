namespace YTLiveChat;

/// <summary>The creator asks the chat for questions.</summary>
public sealed record CallForQuestionsBannerItem : BannerItem
{
    /// <summary>Gets what the creator wrote.</summary>
    public required IReadOnlyList<MessagePart> Message { get; init; }

    /// <summary>Gets the creator's handle.</summary>
    public string? CreatorHandle { get; init; }

    /// <summary>Gets the creator's profile picture.</summary>
    public ChatImage? CreatorAvatar { get; init; }

    /// <summary>Gets YouTube's name for the feature: "Q&amp;A".</summary>
    public string? FeatureLabel { get; init; }
}
