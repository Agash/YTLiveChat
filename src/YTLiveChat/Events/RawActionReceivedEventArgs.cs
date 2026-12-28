using System.Text.Json;

namespace YTLiveChat.Events;

/// <summary>YouTube sent a change of the chat, of a kind this library knows or not.</summary>
public sealed class RawActionReceivedEventArgs : EventArgs
{
    /// <summary>Gets the change as sent.</summary>
    public required JsonElement RawAction { get; init; }

    /// <summary>Gets the chat item read from it, when it is one.</summary>
    public ChatItem? ParsedChatItem { get; init; }
}
