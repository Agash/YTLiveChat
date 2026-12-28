namespace YTLiveChat;

/// <summary>A summary of the last messages written by YouTube's AI, which it tries out on long streams.</summary>
public sealed record ChatSummaryBannerItem : BannerItem
{
    /// <summary>Gets the summary's own id.</summary>
    public string? SummaryId { get; init; }

    /// <summary>Gets the text: a bold title, a subdued note that it is written by AI, and the summary.</summary>
    public required IReadOnlyList<MessagePart> Message { get; init; }
}
