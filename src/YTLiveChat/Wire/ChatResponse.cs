namespace YTLiveChat.Wire;

/// <summary>The answer to a chat request. The actions stay raw, so one that cannot be read does not cost the others.</summary>
internal sealed record ChatResponse
{
    public ContinuationContents? ContinuationContents { get; init; }

    public FrameworkUpdates? FrameworkUpdates { get; init; }
}
