namespace YTLiveChat;

/// <summary>The payment of a Super Chat or Super Sticker. Colors are six-digit hex codes such as <c>1565C0</c>.</summary>
public sealed record Superchat
{
    /// <summary>Gets the amount as YouTube shows it: "$5.00", "¥1,000".</summary>
    public required string AmountString { get; init; }

    /// <summary>Gets the amount as a number; null when <see cref="AmountString"/> has none that can be read.</summary>
    public decimal? AmountValue { get; init; }

    /// <summary>
    /// Gets the ISO 4217 currency code. A bare "$" is USD and "¥" is JPY, as YouTube writes them; null when
    /// <see cref="AmountString"/> names no known currency.
    /// </summary>
    public string? Currency { get; init; }

    /// <summary>Gets the color of the body, or of a Super Sticker's card.</summary>
    public required string BodyBackgroundColor { get; init; }

    /// <summary>Gets the color of the message; null for a Super Sticker.</summary>
    public string? BodyTextColor { get; init; }

    /// <summary>Gets the color of the header; null for a Super Sticker.</summary>
    public string? HeaderBackgroundColor { get; init; }

    /// <summary>Gets the color of the header's text; null for a Super Sticker.</summary>
    public string? HeaderTextColor { get; init; }

    /// <summary>Gets the color of the author's name.</summary>
    public string? AuthorNameTextColor { get; init; }

    /// <summary>Gets the sticker, for a Super Sticker; its description is the sticker's text.</summary>
    public ChatImage? Sticker { get; init; }

    /// <summary>
    /// Gets the key the number of replies is updated under (<see cref="ReplyCountItem.EntityKey"/>), when viewers can
    /// reply.
    /// </summary>
    public string? ReplyCountEntityKey { get; init; }
}
