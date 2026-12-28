namespace YTLiveChat.Wire;

internal sealed record GiftPopupViewModel
{
    public string? Id { get; init; }

    public ContentText? AuthorName { get; init; }

    public ImageNode? AttributionImage { get; init; }

    public int? ComboCount { get; init; }
}
