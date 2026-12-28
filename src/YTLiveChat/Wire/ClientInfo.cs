namespace YTLiveChat.Wire;

internal sealed record ClientInfo
{
    public required string ClientName { get; init; }

    public required string ClientVersion { get; init; }

    public required string Hl { get; init; }
}
