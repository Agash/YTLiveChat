namespace YTLiveChat.Tools.Checks;

/// <summary>Listens to everything a client raises.</summary>
internal static class ClientEvents
{
    public static void Subscribe(IYTLiveChatClient client, Action<EventArgs> observe)
    {
        void Observe(object? sender, EventArgs args) => observe(args);
        client.InitialPageLoaded += Observe;
        client.ChatStopped += Observe;
        client.ErrorOccurred += Observe;
        client.ChatRecovered += Observe;
        client.LivestreamStarted += Observe;
        client.LivestreamEnded += Observe;
        client.LivestreamInaccessible += Observe;
        client.WaitingForLivestream += Observe;
        client.ChatReceived += Observe;
        client.ChatItemDeleted += Observe;
        client.ChatItemsDeletedByAuthor += Observe;
        client.ChatItemReplaced += Observe;
        client.GiftReceived += Observe;
        client.GiftComboUpdated += Observe;
        client.PollUpdated += Observe;
        client.PollClosed += Observe;
        client.BannerAdded += Observe;
        client.BannerRemoved += Observe;
        client.EngagementMessageReceived += Observe;
        client.ChatModeChanged += Observe;
        client.CreatorGoalReceived += Observe;
        client.ReactionsReceived += Observe;
        client.ReplyCountReceived += Observe;
        client.StreamMetadataUpdated += Observe;
        client.RawActionReceived += Observe;
        client.EntityMutationReceived += Observe;
    }
}
