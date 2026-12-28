using System.Text.Json;

namespace YTLiveChat;

/// <summary>
/// A change of the state YouTube keeps beside the chat: goals, reactions, polls, replies to Super Chats, the viewer
/// leaderboard and whatever it adds. What this library knows also has an event of its own.
/// </summary>
public sealed record EntityMutation
{
    /// <summary>Gets the key of what changed, the same in every update.</summary>
    public required string EntityKey { get; init; }

    /// <summary>
    /// Gets the kind, for example <c>creatorGoalEntity</c>; empty for a removal that does not tell.
    /// </summary>
    public required string PayloadType { get; init; }

    /// <summary>Gets a value indicating whether it was removed.</summary>
    public bool IsDelete { get; init; }

    /// <summary>Gets the state as sent; <see cref="JsonValueKind.Undefined"/> for a removal.</summary>
    public JsonElement Payload { get; init; }
}
