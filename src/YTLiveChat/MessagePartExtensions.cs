namespace YTLiveChat;

/// <summary>Reads a text made of <see cref="MessagePart"/>s.</summary>
public static class MessagePartExtensions
{
    /// <summary>The parts as plain text, with <see cref="EmojiPart.EmojiText"/> for each emoji.</summary>
    /// <param name="parts">The parts.</param>
    /// <returns>The text.</returns>
    public static string ToPlainText(this IEnumerable<MessagePart> parts) => string.Concat(parts);
}
