namespace YTLiveChat;

/// <summary>What a notice of YouTube is about.</summary>
public enum EngagementMessageType
{
    /// <summary>Something this version does not recognize; the text tells.</summary>
    Unknown,

    /// <summary>The welcome with a reminder of the community guidelines, shown when the chat opens.</summary>
    CommunityGuidelines,

    /// <summary>Only subscribers may write.</summary>
    SubscribersOnly,

    /// <summary>
    /// The result of a poll as text, shown shortly after it closed; <see cref="IYTLiveChatClient.PollClosed"/> has it
    /// as numbers.
    /// </summary>
    PollResult,
}
