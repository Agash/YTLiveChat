namespace YTLiveChat.Wire;

internal sealed record BackgroundGradient
{
    public IReadOnlyList<long>? Colors { get; init; }
}
