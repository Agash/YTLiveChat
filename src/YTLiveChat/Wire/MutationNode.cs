using System.Text.Json;

namespace YTLiveChat.Wire;

internal sealed record MutationNode
{
    public string? EntityKey { get; init; }

    public string? Type { get; init; }

    public Dictionary<string, JsonElement>? Payload { get; init; }
}
