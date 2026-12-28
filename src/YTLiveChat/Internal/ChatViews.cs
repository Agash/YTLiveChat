using YTLiveChat.Wire;

namespace YTLiveChat.Internal;

/// <summary>The two views of a chat and the tokens to go on with.</summary>
internal static class ChatViews
{
    /// <summary>
    /// The token of the view with every message; null when it is the one being read. A chat opens with the top chat,
    /// which hides what YouTube considers potential spam. The first answer's header lists both, the top chat first and
    /// every message second, under names that depend on the language (observed 2026-11-17).
    /// </summary>
    public static string? AllMessages(ChatContinuation? chat) =>
        chat?.Header?.LiveChatHeaderRenderer?.ViewSelector?.SortFilterSubMenuRenderer?.SubMenuItems
            is [_, { Selected: false } all, ..]
            ? all.Continuation?.ReloadContinuationData?.Continuation
            : null;

    /// <summary>The token for the next request; null when the chat is closed.</summary>
    public static ContinuationData? Next(ChatContinuation? chat) =>
        chat?.Continuations is [var next, ..]
            ? next.InvalidationContinuationData
                ?? next.TimedContinuationData
                ?? next.LiveChatReplayContinuationData
            : null;
}
