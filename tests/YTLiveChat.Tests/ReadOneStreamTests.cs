using System.Net;
using YTLiveChat.Events;
using YTLiveChat.Tests.TestData;

namespace YTLiveChat.Tests;

/// <summary>Reads the chat of one video.</summary>
[TestClass]
public sealed class ReadOneStreamTests
{
    private static readonly LiveChatSource _video = LiveChatSource.FromVideoId("video");

    public required TestContext TestContext { get; init; }

    private CancellationToken Token => TestContext.CancellationToken;

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_LiveStream_RaisesPageStartMessagesAndEnd()
    {
        await using ClientRig rig = new(TestContext);
        _ = rig
            .YouTube.Answer("watch?v=video", Pages.Watch("video"))
            .Answer("get_live_chat#start", Pages.Chat("second", Fixtures.Message("m1")))
            .Answer("get_live_chat#second", Pages.Chat(next: null, Fixtures.Message("m2")));

        rig.Client.Start(_video);
        ChatStoppedEventArgs stopped = await rig.Events.WaitForAsync<ChatStoppedEventArgs>(Token);

        Assert.AreEqual(ChatStopReason.StreamEnded, stopped.Reason);
        Assert.IsNull(stopped.Error);
        InitialPageLoadedEventArgs page = rig.Events.All<InitialPageLoadedEventArgs>().Single();
        Assert.AreEqual("video", page.VideoId);
        Assert.AreEqual("UCchannel", page.ChannelId);
        Assert.AreEqual("video", rig.Events.All<LivestreamStartedEventArgs>().Single().VideoId);
        Assert.AreEqual(
            LivestreamEndReason.ChatClosed,
            rig.Events.All<LivestreamEndedEventArgs>().Single().Reason
        );
        Assert.AreSequenceEqual(["m1", "m2"], Ids(rig));
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_FirstAnswerWithTwoViews_ReadsEveryMessageOnce()
    {
        await using ClientRig rig = new(TestContext);
        _ = rig
            .YouTube.Answer("watch?v=video", Pages.Watch("video"))
            .Answer("get_live_chat#start", Pages.ChatWithViews("top-next", Fixtures.Message("m1")))
            .Answer(
                "get_live_chat#all",
                Pages.Chat(next: null, Fixtures.Message("m1"), Fixtures.Message("m2"))
            );

        rig.Client.Start(_video);
        _ = await rig.Events.WaitForAsync<ChatStoppedEventArgs>(Token);

        Assert.AreSequenceEqual(["m1", "m2"], Ids(rig));
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_TopChat_StaysThere()
    {
        await using ClientRig rig = new(
            TestContext,
            new YTLiveChatOptions { ChatView = ChatView.TopChat }
        );
        _ = rig
            .YouTube.Answer("watch?v=video", Pages.Watch("video"))
            .Answer("get_live_chat#start", Pages.ChatWithViews(next: null, Fixtures.Message("m1")));

        rig.Client.Start(_video);
        _ = await rig.Events.WaitForAsync<ChatStoppedEventArgs>(Token);

        Assert.AreSequenceEqual(["m1"], Ids(rig));
        Assert.AreEqual(0, rig.YouTube.Count("get_live_chat#all"));
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    [DataRow("player-live.json", DisplayName = "The player says it is live")]
    [DataRow("player-sign-in-check.json", DisplayName = "The player is refused")]
    public async Task Start_WaitingRoom_StartsWhenTheStreamDoes(string player)
    {
        await using ClientRig rig = new(TestContext);
        _ = rig
            .YouTube.Answer("watch?v=video", Pages.Watch("video", isLive: false))
            .Answer("player", Fixtures.Text("player-waiting.json"), Fixtures.Text(player))
            .Answer("updated_metadata", Fixtures.Text("metadata-live.json"))
            .Answer(ClientRig.Chat, Pages.Chat("next"));
        int checks = 0;
        rig.Client.LivestreamStarted += (_, _) =>
        {
            checks = rig.YouTube.Count("player");
            _ = rig.YouTube.Answer(ClientRig.Chat, Pages.Chat(next: null));
        };

        rig.Client.Start(_video);
        _ = await rig.Events.WaitForAsync<ChatStoppedEventArgs>(Token);

        Assert.AreEqual(2, checks);
        Assert.AreEqual("video", rig.Events.All<LivestreamEndedEventArgs>().Single().VideoId);
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_WaitingRoomThatCloses_NeverWasLive()
    {
        await using ClientRig rig = new(TestContext);
        _ = rig
            .YouTube.Answer("watch?v=video", Pages.Watch("video", isLive: false))
            .Answer("player", Fixtures.Text("player-waiting.json"))
            .Answer(ClientRig.Chat, Pages.Chat("next"), Pages.Chat(next: null));

        rig.Client.Start(_video);
        _ = await rig.Events.WaitForAsync<ChatStoppedEventArgs>(Token);

        Assert.IsEmpty(rig.Events.All<LivestreamStartedEventArgs>());
        Assert.IsEmpty(rig.Events.All<LivestreamEndedEventArgs>());
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_RequestsThatFail_AreRepeatedAndRecover()
    {
        await using ClientRig rig = new(TestContext);
        _ = rig
            .YouTube.Answer("watch?v=video", Pages.Watch("video"))
            .Answer(
                ClientRig.Chat,
                new HttpRequestException("reset"),
                new TaskCanceledException("timed out", new TimeoutException()),
                HttpStatusCode.TooManyRequests,
                "<html>not JSON</html>",
                Pages.Chat(next: null, Fixtures.Message("m1"))
            );

        rig.Client.Start(_video);
        ChatStoppedEventArgs stopped = await rig.Events.WaitForAsync<ChatStoppedEventArgs>(Token);

        Assert.AreEqual(ChatStopReason.StreamEnded, stopped.Reason);
        Assert.HasCount(4, rig.Events.All<ErrorOccurredEventArgs>());
        Assert.HasCount(1, rig.Events.All<ChatRecoveredEventArgs>());
        Assert.AreSequenceEqual(["m1"], Ids(rig));
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_RequestsThatKeepFailing_EndWithTheError()
    {
        await using ClientRig rig = new(TestContext);
        HttpRequestException failure = new("reset");
        _ = rig
            .YouTube.Answer("watch?v=video", Pages.Watch("video"))
            .Answer(ClientRig.Chat, failure);

        rig.Client.Start(_video);
        ChatStoppedEventArgs stopped = await rig.Events.WaitForAsync<ChatStoppedEventArgs>(Token);

        Assert.AreEqual(ChatStopReason.Failed, stopped.Reason);
        Assert.AreSame(failure, stopped.Error);
        Assert.HasCount(6, rig.Events.All<ErrorOccurredEventArgs>());
        Assert.AreEqual(
            LivestreamEndReason.ChatFailed,
            rig.Events.All<LivestreamEndedEventArgs>().Single().Reason
        );
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_VideoThatDoesNotExist_FailsWithTheReason()
    {
        await using ClientRig rig = new(TestContext);

        rig.Client.Start(_video);
        ChatStoppedEventArgs stopped = await rig.Events.WaitForAsync<ChatStoppedEventArgs>(Token);

        LiveChatException error = Assert.IsInstanceOfType<LiveChatException>(stopped.Error);
        Assert.AreEqual(LiveChatFailure.VideoUnavailable, error.Failure);
        Assert.AreEqual("video", error.VideoId);
        Assert.AreSame(error, rig.Events.All<ErrorOccurredEventArgs>().Single().Error);
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_PollThatCloses_CarriesItsLastVotes()
    {
        await using ClientRig rig = new(TestContext);
        _ = rig
            .YouTube.Answer("watch?v=video", Pages.Watch("video"))
            .Answer(
                ClientRig.Chat,
                Pages.Chat(next: null, PollSamples.AtTheEnd, PollSamples.Closed)
            );

        rig.Client.Start(_video);
        PollClosedEventArgs closed = await rig.Events.WaitForAsync<PollClosedEventArgs>(Token);

        Assert.AreEqual("token-14", closed.PollId);
        Assert.IsNotNull(closed.FinalPoll);
        Assert.AreEqual(1972, closed.FinalPoll.TotalVotes);
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_GiftCombo_RaisesTheGiftOnceThenEachTotal()
    {
        await using ClientRig rig = new(TestContext);
        string[] combo = GiftSamples.Combo();
        _ = rig
            .YouTube.Answer("watch?v=video", Pages.Watch("video"))
            .Answer(
                ClientRig.Chat,
                Pages.Chat("next", combo[..2]),
                Pages.Chat(next: null, combo[2..])
            );

        rig.Client.Start(_video);
        _ = await rig.Events.WaitForAsync<ChatStoppedEventArgs>(Token);

        Assert.AreEqual(
            "UCcombosender0000000000",
            rig.Events.All<GiftReceivedEventArgs>().Single().Gift.AuthorChannelId
        );
        Assert.AreSequenceEqual(
            [2, 3, 4, 5],
            rig.Events.All<GiftComboUpdatedEventArgs>().Select(static e => e.ComboCount)
        );
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_ActionThatCannotBeRead_IsRaisedRawAndTheRestIsRead()
    {
        await using ClientRig rig = new(TestContext);
        _ = rig
            .YouTube.Answer("watch?v=video", Pages.Watch("video"))
            .Answer(
                ClientRig.Chat,
                Pages.Chat(
                    next: null,
                    """{"addChatItemAction":{"item":{"liveChatTextMessageRenderer":"changed"}}}""",
                    Fixtures.Message("m1"),
                    """{"somethingNew":{"id":1}}"""
                )
            );

        rig.Client.Start(_video);
        _ = await rig.Events.WaitForAsync<ChatStoppedEventArgs>(Token);

        IReadOnlyList<RawActionReceivedEventArgs> raw =
            rig.Events.All<RawActionReceivedEventArgs>();
        Assert.AreSequenceEqual([null, "m1", null], raw.Select(static e => e.ParsedChatItem?.Id));
        Assert.IsTrue(raw[2].RawAction.TryGetProperty("somethingNew", out _));
        Assert.IsEmpty(rig.Events.All<ErrorOccurredEventArgs>());
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_StateBesideTheChat_IsRaised()
    {
        await using ClientRig rig = new(TestContext);
        _ = rig
            .YouTube.Answer("watch?v=video", Pages.Watch("video"))
            .Answer(ClientRig.Chat, Fixtures.Text("goal-and-reactions.json"));

        rig.Client.Start(_video);
        CreatorGoalReceivedEventArgs goal =
            await rig.Events.WaitForAsync<CreatorGoalReceivedEventArgs>(Token);

        Assert.AreEqual(15L, goal.CreatorGoal.TargetCount);
        _ = await rig.Events.WaitForAsync<EntityMutationReceivedEventArgs>(Token, static e =>
            e.Mutation.PayloadType == "emojiFountainDataEntity"
        );
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task StreamMetadataUpdated_WithAListener_IsRaised()
    {
        await using ClientRig rig = new(TestContext);
        _ = rig
            .YouTube.Answer("watch?v=video", Pages.Watch("video"))
            .Answer("updated_metadata", Fixtures.Text("metadata-live.json"))
            .Answer(ClientRig.Chat, Pages.Chat("next"));
        TaskCompletionSource<StreamMetadataItem> metadata = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        rig.Client.StreamMetadataUpdated += (_, e) => _ = metadata.TrySetResult(e.Metadata);

        rig.Client.Start(_video);

        Assert.AreEqual(2310L, (await metadata.Task.WaitAsync(Token)).ViewerCount);
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task ChatReceived_HandlerThatThrows_DoesNotEndTheChat()
    {
        await using ClientRig rig = new(TestContext);
        _ = rig
            .YouTube.Answer("watch?v=video", Pages.Watch("video"))
            .Answer(
                ClientRig.Chat,
                Pages.Chat(next: null, Fixtures.Message("m1"), Fixtures.Message("m2"))
            );
        rig.Client.ChatReceived += static (_, _) =>
            throw new InvalidOperationException("A mistake of the handler.");

        rig.Client.Start(_video);
        ChatStoppedEventArgs stopped = await rig.Events.WaitForAsync<ChatStoppedEventArgs>(Token);

        Assert.AreEqual(ChatStopReason.StreamEnded, stopped.Reason);
        Assert.AreSequenceEqual(["m1", "m2"], Ids(rig));
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task StopAsync_WhileReading_WaitsUntilEverythingIsRaised()
    {
        await using ClientRig rig = new(TestContext);
        _ = rig
            .YouTube.Answer("watch?v=video", Pages.Watch("video"))
            .Answer(ClientRig.Chat, Pages.Chat("next", Fixtures.Message("m1")));
        rig.Client.Start(_video);
        _ = await rig.Events.WaitForAsync<ChatReceivedEventArgs>(Token);

        await rig.Client.StopAsync();

        Assert.AreEqual(
            ChatStopReason.Stopped,
            rig.Events.All<ChatStoppedEventArgs>().Single().Reason
        );
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_WhileReading_StopsTheFirstBeforeTheSecond()
    {
        await using ClientRig rig = new(TestContext);
        _ = rig
            .YouTube.Answer("watch?v=video", Pages.Watch("video"))
            .Answer("watch?v=other", Pages.Watch("other", "other-start"))
            .Answer("get_live_chat#start", Pages.Chat("start"))
            .Answer("get_live_chat#other-start", Pages.Chat(next: null));
        rig.Client.Start(_video);
        _ = await rig.Events.WaitForAsync<LivestreamStartedEventArgs>(Token);

        rig.Client.Start(LiveChatSource.FromVideoId("other"));
        _ = await rig.Events.WaitForAsync<ChatStoppedEventArgs>(Token, static e =>
            e.Reason == ChatStopReason.StreamEnded
        );

        Assert.AreSequenceEqual(
            [ChatStopReason.Stopped, ChatStopReason.StreamEnded],
            rig.Events.All<ChatStoppedEventArgs>().Select(static e => e.Reason)
        );
        Assert.AreSequenceEqual(
            ["video", "other"],
            rig.Events.All<InitialPageLoadedEventArgs>().Select(static e => e.VideoId)
        );
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task StreamChatItemsAsync_UntilTheEnd_YieldsEveryItem()
    {
        await using ClientRig rig = new(TestContext);
        _ = rig
            .YouTube.Answer("watch?v=video", Pages.Watch("video"))
            .Answer(
                ClientRig.Chat,
                Pages.Chat("next", Fixtures.Message("m1")),
                Pages.Chat(next: null, Fixtures.Message("m2"))
            );
        List<string> ids = [];

        await foreach (ChatItem item in rig.Client.StreamChatItemsAsync(_video, Token))
        {
            ids.Add(item.Id);
        }

        Assert.AreSequenceEqual(["m1", "m2"], ids);
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task StreamRawActionsAsync_LeftEarly_StopsReading()
    {
        await using ClientRig rig = new(TestContext);
        _ = rig
            .YouTube.Answer("watch?v=video", Pages.Watch("video"))
            .Answer(ClientRig.Chat, Pages.Chat("next", Fixtures.Message("m1")));

        await foreach (
            RawActionReceivedEventArgs action in rig.Client.StreamRawActionsAsync(_video, Token)
        )
        {
            Assert.IsNotNull(action.ParsedChatItem);
            Assert.AreEqual("m1", action.ParsedChatItem.Id);
            break;
        }

        ChatStoppedEventArgs stopped = await rig.Events.WaitForAsync<ChatStoppedEventArgs>(Token);
        Assert.AreEqual(ChatStopReason.Stopped, stopped.Reason);
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task StreamChatItemsAsync_ChatThatCannotBeRead_ThrowsTheReason()
    {
        await using ClientRig rig = new(TestContext);

        LiveChatException error = await Assert.ThrowsExactlyAsync<LiveChatException>(async () =>
        {
            await foreach (ChatItem _ in rig.Client.StreamChatItemsAsync(_video, Token))
            {
                Assert.Fail("There is no chat.");
            }
        });

        Assert.AreEqual(LiveChatFailure.VideoUnavailable, error.Failure);
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task RawActionLogPath_Set_WritesOneChangePerLine()
    {
        string folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        string path = Path.Combine(folder, "actions.jsonl");
        await using ClientRig rig = new(
            TestContext,
            new YTLiveChatOptions { RawActionLogPath = path }
        );
        _ = rig
            .YouTube.Answer("watch?v=video", Pages.Watch("video"))
            .Answer(
                ClientRig.Chat,
                Pages
                    .Chat(next: null, Fixtures.Message("m1"), Fixtures.Message("m2"))
                    .ReplaceLineEndings("\r\n")
            );

        rig.Client.Start(_video);
        _ = await rig.Events.WaitForAsync<ChatStoppedEventArgs>(Token);

        string[] lines = await File.ReadAllLinesAsync(path, Token);
        Assert.AreSequenceEqual(
            ["m1", "m2"],
            lines.Select(static line => Fixtures.ChatItem(line)?.Id)
        );
        Directory.Delete(folder, recursive: true);
    }

    private static IEnumerable<string> Ids(ClientRig rig) =>
        rig.Events.All<ChatReceivedEventArgs>().Select(static e => e.ChatItem.Id);
}
