namespace YTLiveChat.Wire;

internal sealed record RemoveByAuthorAction
{
    public string? ExternalChannelId { get; init; }
}
