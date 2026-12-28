using System.Text.Json;

namespace YTLiveChat.Wire;

internal sealed record ReplayItemAction
{
    public IReadOnlyList<JsonElement>? Actions { get; init; }

    public long VideoOffsetTimeMsec { get; init; }
}
