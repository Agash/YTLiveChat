namespace YTLiveChat.Wire;

internal sealed record AttachedText
{
    public IReadOnlyList<AttachmentRun>? AttachmentRuns { get; init; }
}
