using System.Diagnostics.CodeAnalysis;
using YTLiveChat.Events;

namespace YTLiveChat.Sample;

/// <summary>Writes the events of a chat to the console.</summary>
[SuppressMessage("Usage", "MA0076", Justification = "The program runs with the invariant culture.")]
internal static class ChatPrinter
{
    public static void Print(StreamDetails? details) =>
        Console.WriteLine(
            details is null
                ? "The channel has no stream right now."
                : $"{details.Title}\n{details.ChannelTitle}, {details.Status}, {details.ViewerCount:N0} viewers, "
                    + $"{details.LikeCount:N0} likes\n"
        );

    /// <summary>Reads a chat until it stops.</summary>
    /// <returns>False when it stopped because of an error.</returns>
    public static async Task<bool> RunAsync(
        IYTLiveChatClient client,
        LiveChatSource source,
        CancellationToken cancellationToken
    )
    {
        TaskCompletionSource<ChatStoppedEventArgs> stopped = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        client.ChatStopped += (_, e) => stopped.TrySetResult(e);
        client.WaitingForLivestream += static (_, _) =>
            Console.WriteLine("Waiting for the next stream.");
        client.LivestreamStarted += static (_, e) =>
            Console.WriteLine($"Live: https://youtu.be/{e.VideoId}");
        client.ErrorOccurred += static (_, e) =>
            Console.WriteLine($"A request failed: {e.Error.Message}");
        client.ChatReceived += static (_, e) => Print(e.ChatItem);
        client.GiftReceived += static (_, e) =>
            Console.WriteLine($"GIFT {e.Gift.AuthorHandle}: {e.Gift.GiftItemName}");
        client.GiftComboUpdated += static (_, e) =>
            Console.WriteLine($"GIFT {e.AuthorHandle}: now {e.ComboCount} times");
        client.PollUpdated += static (_, e) => Print(e.Poll);
        client.BannerAdded += static (_, e) => Print(e.Banner);

        client.Start(source);
        await using CancellationTokenRegistration _ = cancellationToken.Register(client.Stop);
        ChatStoppedEventArgs end = await stopped.Task;
        Console.WriteLine(end.Error?.Message ?? $"The chat ended: {end.Reason}");
        return end.Error is null;
    }

    private static void Print(ChatItem item)
    {
        // The ticker above the chat repeats messages that are in the chat too.
        if (item.IsTicker)
        {
            return;
        }

        string kind = item switch
        {
            { Superchat: { Sticker: not null } sticker } =>
                $"SUPER STICKER {sticker.AmountString} ",
            { Superchat: { } superChat } => $"SUPER CHAT {superChat.AmountString} ",
            { MembershipDetails: { } membership } => $"{Describe(membership)} ",
            _ => string.Empty,
        };
        Console.WriteLine(
            $"{item.Timestamp:HH:mm:ss} {kind}{item.Author.Name}: {item.Message.ToPlainText()}"
        );
    }

    private static string Describe(MembershipDetails membership) =>
        membership.EventType switch
        {
            MembershipEventType.New => $"NEW MEMBER {membership.LevelName}",
            MembershipEventType.Upgraded => $"UPGRADED TO {membership.LevelName}",
            MembershipEventType.Milestone => $"MEMBER FOR {membership.MilestoneMonths} MONTHS",
            MembershipEventType.GiftPurchase => $"GIVES {membership.GiftCount} MEMBERSHIPS",
            MembershipEventType.GiftRedemption =>
                $"RECEIVES A MEMBERSHIP FROM {membership.GifterUsername}",
            _ => "MEMBERSHIP",
        };

    private static void Print(PollItem poll) =>
        Console.WriteLine(
            $"POLL {poll.Question.ToPlainText()} "
                + string.Join(
                    ", ",
                    poll.Choices.Select(static c => $"{c.Text.ToPlainText()} {c.VoteRatio:P0}")
                )
        );

    private static void Print(BannerItem banner) =>
        Console.WriteLine(
            banner switch
            {
                PinnedMessageBannerItem pinned =>
                    $"PINNED {pinned.Item.Author.Name}: {pinned.Item.Message.ToPlainText()}",
                RedirectBannerItem redirect =>
                    $"NEXT {redirect.ChannelHandle}: https://youtu.be/{redirect.VideoId}",
                RaidBannerItem raid => $"RAID {raid.Message.ToPlainText()}",
                ChatSummaryBannerItem summary => $"SUMMARY {summary.Message.ToPlainText()}",
                CallForQuestionsBannerItem questions =>
                    $"QUESTIONS {questions.Message.ToPlainText()}",
            }
        );
}
