using System.Text.Json;

namespace YTLiveChat.Wire;

internal sealed record ChatContinuation
{
    public IReadOnlyList<ContinuationNode>? Continuations { get; init; }

    public IReadOnlyList<JsonElement>? Actions { get; init; }

    public ChatHeader? Header { get; init; }
}
