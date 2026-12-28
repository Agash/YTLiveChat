namespace YTLiveChat.Wire;

internal sealed record ChannelMetadataRenderer
{
    public string? ExternalId { get; init; }

    public string? Title { get; init; }

    public string? Description { get; init; }

    public string? Keywords { get; init; }

    public string? VanityChannelUrl { get; init; }
}
