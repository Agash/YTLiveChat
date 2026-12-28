namespace YTLiveChat.Wire;

internal sealed record ImageSource
{
    public string? Url { get; init; }

    public int Width { get; init; }

    public ClientResource? ClientResource { get; init; }
}
