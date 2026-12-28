namespace YTLiveChat.Wire;

/// <summary>An entry of the streams tab since 2026.</summary>
internal sealed record LockupViewModel
{
    public string? ContentId { get; init; }

    public string? ContentType { get; init; }

    public LockupImage? ContentImage { get; init; }

    public LockupMetadata? Metadata { get; init; }
}
