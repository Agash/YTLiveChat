namespace YTLiveChat.Wire;

/// <summary>Where an endpoint leads: an address, or a path on YouTube.</summary>
internal sealed record WebCommandMetadata
{
    public string? Url { get; init; }
}
