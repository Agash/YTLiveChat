namespace YTLiveChat;

/// <summary>A view of the live chat.</summary>
public enum ChatView
{
    /// <summary>Every message (YouTube's "Live chat").</summary>
    AllMessages,

    /// <summary>The view YouTube opens with ("Top chat"), without messages it considers potential spam.</summary>
    TopChat,
}
