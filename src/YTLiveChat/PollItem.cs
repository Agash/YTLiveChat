namespace YTLiveChat;

/// <summary>A poll as it stands: just opened, or with the votes of the latest update.</summary>
public sealed record PollItem
{
    /// <summary>Gets the poll's id, the same in every update.</summary>
    public required string PollId { get; init; }

    /// <summary>Gets the question; empty when the creator asked none.</summary>
    public IReadOnlyList<MessagePart> Question { get; init; } = [];

    /// <summary>Gets the choices, in the order they are shown.</summary>
    public required IReadOnlyList<PollChoice> Choices { get; init; }

    /// <summary>Gets how many votes were cast; null when YouTube does not tell.</summary>
    public long? TotalVotes { get; init; }

    /// <summary>Gets the handle of the channel that asks.</summary>
    public string? CreatorHandle { get; init; }

    /// <summary>Gets a value indicating whether the poll just opened, as opposed to an update of its votes.</summary>
    public bool IsNew { get; init; }

    /// <summary>Gets the poll's type as sent, for example <c>LIVE_CHAT_POLL_TYPE_CREATOR</c>.</summary>
    public string? PollType { get; init; }
}
