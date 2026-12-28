namespace YTLiveChat.Wire;

internal sealed record AvailabilityMessage
{
    public PlainMessageRenderer? MessageRenderer { get; init; }
}
