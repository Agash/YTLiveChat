namespace YTLiveChat.Wire;

internal sealed record PlayerResponse
{
    public PlayabilityStatus? PlayabilityStatus { get; init; }

    public VideoDetails? VideoDetails { get; init; }

    public PlayerMicroformat? Microformat { get; init; }
}
