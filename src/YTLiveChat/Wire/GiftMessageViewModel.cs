namespace YTLiveChat.Wire;

internal sealed record GiftMessageViewModel
{
    public string? Id { get; init; }

    public ContentText? Text { get; init; }

    public ContentText? AuthorName { get; init; }

    public ImageNode? Image { get; init; }

    public ImageNode? GiftImage { get; init; }

    public string? GiftImageA11yLabel { get; init; }

    public AvatarContainer? AuthorAvatar { get; init; }
}
