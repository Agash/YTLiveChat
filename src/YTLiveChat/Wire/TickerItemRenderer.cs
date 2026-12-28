namespace YTLiveChat.Wire;

/// <summary>An entry of the ticker above the chat, around the item it was made from.</summary>
internal sealed record TickerItemRenderer
{
    public string? Id { get; init; }

    public TextNode? AuthorUsername { get; init; }

    public ImageNode? AuthorPhoto { get; init; }

    public ImageNode? SponsorPhoto { get; init; }

    public string? AuthorExternalChannelId { get; init; }

    public int DurationSec { get; init; }

    public int FullDurationSec { get; init; }

    public ShowItemEndpoint? ShowItemEndpoint { get; init; }
}
