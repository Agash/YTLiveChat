namespace YTLiveChat.Wire;

internal sealed record MetadataAction
{
    public UpdateViewershipAction? UpdateViewershipAction { get; init; }

    public UpdateDateTextAction? UpdateDateTextAction { get; init; }

    public UpdateTitleAction? UpdateTitleAction { get; init; }

    public UpdateDescriptionAction? UpdateDescriptionAction { get; init; }
}
