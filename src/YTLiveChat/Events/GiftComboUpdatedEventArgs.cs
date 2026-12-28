namespace YTLiveChat.Events;

/// <summary>The sender of a gift sent it again.</summary>
public sealed class GiftComboUpdatedEventArgs : EventArgs
{
    /// <summary>Gets the <see cref="GiftItem.Id"/> of the first one.</summary>
    public required string GiftId { get; init; }

    /// <summary>Gets the sender's handle with its <c>@</c>.</summary>
    public required string AuthorHandle { get; init; }

    /// <summary>Gets the sender's channel id, when YouTube names it.</summary>
    public string? AuthorChannelId { get; init; }

    /// <summary>Gets the gift's key, as in <see cref="GiftItem.GiftKey"/>.</summary>
    public string? GiftKey { get; init; }

    /// <summary>Gets how many were sent so far, the first included.</summary>
    public required int ComboCount { get; init; }
}
