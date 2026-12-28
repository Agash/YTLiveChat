namespace YTLiveChat.Wire;

/// <summary>An image the web client brings itself, by name.</summary>
internal sealed record ClientResource
{
    public string? ImageName { get; init; }

    public long? ImageColor { get; init; }
}
