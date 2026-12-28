namespace YTLiveChat.Wire;

internal sealed record QuestionsRenderer
{
    public TextNode? QuestionMessage { get; init; }

    public TextNode? CreatorAuthorName { get; init; }

    public ImageNode? CreatorAvatar { get; init; }

    public TextNode? FeatureLabel { get; init; }
}
