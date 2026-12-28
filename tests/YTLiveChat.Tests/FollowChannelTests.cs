using System.Net;
using YTLiveChat.Events;
using YTLiveChat.Tests.TestData;

namespace YTLiveChat.Tests;

/// <summary>Follows a channel from stream to stream.</summary>
[TestClass]
public sealed class FollowChannelTests
{
    private const string Live = "@channel/live";
    private const string Streams = "@channel/streams";

    public required TestContext TestContext { get; init; }

    private CancellationToken Token => TestContext.CancellationToken;

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_OfflineChannel_WaitsAndGoesOnAfterAStream()
    {
        await using ClientRig rig = Rig();
        _ = rig
            .YouTube.Answer(Streams, Pages.Streams())
            .Answer(Live, Pages.NoStream, Pages.NoStream, Pages.Watch("video"), Pages.NoStream)
            .Answer(ClientRig.Chat, Pages.Chat(next: null, Fixtures.Message("m1")));

        rig.Client.Start(ClientRig.Source);
        _ = await rig.Events.WaitForAsync<LivestreamEndedEventArgs>(Token);
        await WaitForCountAsync<WaitingForLivestreamEventArgs>(rig, 2);

        Assert.AreEqual(
            ClientRig.Source,
            rig.Events.All<WaitingForLivestreamEventArgs>()[0].Source
        );
        Assert.AreEqual("video", rig.Events.All<LivestreamStartedEventArgs>().Single().VideoId);
        Assert.IsEmpty(rig.Events.All<ChatStoppedEventArgs>());
        Assert.IsEmpty(rig.Events.All<ErrorOccurredEventArgs>());
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_LiveAndScheduledStreams_ReadsTheLiveOne()
    {
        await using ClientRig rig = Rig();
        _ = rig
            .YouTube.Answer(
                Streams,
                Pages.Streams(("soon", StreamStatus.Upcoming), ("live", StreamStatus.Live))
            )
            .Answer("watch?v=live", Pages.Watch("live"))
            .Answer(ClientRig.Chat, Pages.Chat("next"));

        rig.Client.Start(ClientRig.Source);

        Assert.AreEqual(
            "live",
            (await rig.Events.WaitForAsync<LivestreamStartedEventArgs>(Token)).VideoId
        );
        Assert.AreEqual(0, rig.YouTube.Count("watch?v=soon"));
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_OnlyScheduledStreams_WaitsInTheChatOfTheNext()
    {
        await using ClientRig rig = Rig();
        _ = rig
            .YouTube.Answer(
                Streams,
                Pages.Streams(("soon", StreamStatus.Upcoming), ("past", StreamStatus.Past))
            )
            .Answer("watch?v=soon", Pages.Watch("soon", isLive: false))
            .Answer("player", Fixtures.Text("player-waiting.json"))
            .Answer(ClientRig.Chat, Pages.Chat("next"));

        rig.Client.Start(ClientRig.Source);

        Assert.AreEqual(
            "soon",
            (await rig.Events.WaitForAsync<InitialPageLoadedEventArgs>(Token)).VideoId
        );
        Assert.IsEmpty(rig.Events.All<LivestreamStartedEventArgs>());
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_OnlyBroadcastingStreams_PassesOverAScheduledOne()
    {
        await using ClientRig rig = Rig(
            new() { FollowChannel = true, OnlyBroadcastingStreams = true }
        );
        _ = rig
            .YouTube.Answer(Streams, Pages.Streams(("soon", StreamStatus.Upcoming)))
            .Answer(
                Live,
                Pages.Watch("soon", isLive: false),
                Pages.Watch("soon", isLive: false),
                Pages.Watch("live")
            )
            .Answer(ClientRig.Chat, Pages.Chat("next"));

        rig.Client.Start(ClientRig.Source);

        Assert.AreEqual(
            "live",
            (await rig.Events.WaitForAsync<InitialPageLoadedEventArgs>(Token)).VideoId
        );
        Assert.HasCount(1, rig.Events.All<WaitingForLivestreamEventArgs>());
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_PermanentWaitingRoom_MovesToTheStreamThatGoesLive()
    {
        await using ClientRig rig = Rig();
        string room = Pages.Streams(("room", StreamStatus.Upcoming));
        _ = rig
            .YouTube.Answer(
                Streams,
                room,
                room,
                Pages.Streams(("room", StreamStatus.Upcoming), ("live", StreamStatus.Live))
            )
            .Answer("watch?v=room", Pages.Watch("room", isLive: false))
            .Answer("watch?v=live", Pages.Watch("live"))
            .Answer("player", Fixtures.Text("player-waiting.json"))
            .Answer(ClientRig.Chat, Pages.Chat("next"));

        rig.Client.Start(ClientRig.Source);

        Assert.AreEqual(
            "live",
            (await rig.Events.WaitForAsync<LivestreamStartedEventArgs>(Token)).VideoId
        );
        Assert.AreSequenceEqual(
            ["room", "live"],
            rig.Events.All<InitialPageLoadedEventArgs>().Select(static e => e.VideoId)
        );
        Assert.IsEmpty(rig.Events.All<LivestreamEndedEventArgs>());
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_StreamForMembers_IsReportedOnceAndPassedOver()
    {
        await using ClientRig rig = Rig();
        _ = rig
            .YouTube.Answer(Streams, Fixtures.Text("streams.html"))
            .Answer(
                "watch?v=live",
                Fixtures
                    .Text("watch-members-only.html")
                    .Replace("\"video\"", "\"live\"", StringComparison.Ordinal)
            )
            .Answer("watch?v=soon", Pages.Watch("soon", isLive: false))
            .Answer("player", Fixtures.Text("player-waiting.json"))
            .Answer(ClientRig.Chat, Pages.Chat("next"));

        rig.Client.Start(ClientRig.Source);

        Assert.AreEqual(
            "soon",
            (await rig.Events.WaitForAsync<InitialPageLoadedEventArgs>(Token)).VideoId
        );
        LivestreamInaccessibleEventArgs refused = rig
            .Events.All<LivestreamInaccessibleEventArgs>()
            .Single();
        Assert.AreEqual("live", refused.VideoId);
        Assert.AreEqual(LiveChatFailure.MembersOnly, refused.Failure);
        Assert.AreEqual(1, rig.YouTube.Count("watch?v=live"));
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_IgnoredVideo_IsPassedOver()
    {
        await using ClientRig rig = Rig(
            new() { FollowChannel = true, IgnoredVideoIds = ["ignored"] }
        );
        _ = rig
            .YouTube.Answer(Streams, Pages.Streams(("ignored", StreamStatus.Live)))
            .Answer(Live, Pages.Watch("ignored"), Pages.Watch("video"))
            .Answer(ClientRig.Chat, Pages.Chat("next"));

        rig.Client.Start(ClientRig.Source);

        Assert.AreEqual(
            "video",
            (await rig.Events.WaitForAsync<LivestreamStartedEventArgs>(Token)).VideoId
        );
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_SearchThatFails_IsRepeated()
    {
        await using ClientRig rig = Rig();
        _ = rig
            .YouTube.Answer(
                Streams,
                new HttpRequestException("no route"),
                new TaskCanceledException("timed out", new TimeoutException()),
                HttpStatusCode.TooManyRequests,
                Pages.Streams(("live", StreamStatus.Live))
            )
            .Answer("watch?v=live", Pages.Watch("live"))
            .Answer(ClientRig.Chat, Pages.Chat("next"));

        rig.Client.Start(ClientRig.Source);
        _ = await rig.Events.WaitForAsync<InitialPageLoadedEventArgs>(Token);

        Assert.HasCount(3, rig.Events.All<ErrorOccurredEventArgs>());
        Assert.IsEmpty(rig.Events.All<ChatStoppedEventArgs>());
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_ChatThatKeepsFailing_OpensTheSameStreamAgain()
    {
        await using ClientRig rig = Rig();
        HttpRequestException failure = new("reset");
        _ = rig
            .YouTube.Answer(Streams, Pages.Streams(("live", StreamStatus.Live)))
            .Answer("watch?v=live", Pages.Watch("live"), Pages.Watch("live", "again"))
            .Answer("get_live_chat#start", Pages.Chat("second", Fixtures.Message("m1")))
            .Answer("get_live_chat#second", failure)
            .Answer(
                "get_live_chat#again",
                Pages.Chat("again", Fixtures.Message("m1"), Fixtures.Message("m2"))
            );

        rig.Client.Start(ClientRig.Source);
        _ = await rig.Events.WaitForAsync<ChatReceivedEventArgs>(Token, static e =>
            e.ChatItem.Id == "m2"
        );

        Assert.AreSequenceEqual(
            ["m1", "m2"],
            rig.Events.All<ChatReceivedEventArgs>().Select(static e => e.ChatItem.Id)
        );
        Assert.HasCount(1, rig.Events.All<LivestreamStartedEventArgs>());
        Assert.HasCount(1, rig.Events.All<ChatRecoveredEventArgs>());
        Assert.IsEmpty(rig.Events.All<LivestreamEndedEventArgs>());
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_ChannelLiveWithTwoStreams_StaysWithTheOneItReads()
    {
        await using ClientRig rig = Rig();
        _ = rig
            .YouTube.Answer(
                Streams,
                Pages.Streams(("live", StreamStatus.Live), ("vertical", StreamStatus.Live)),
                Pages.Streams(("vertical", StreamStatus.Live), ("live", StreamStatus.Live))
            )
            .Answer("watch?v=live", Pages.Watch("live"), Pages.Watch("live", "again"))
            .Answer("watch?v=vertical", Pages.Watch("vertical", "other"))
            .Answer("get_live_chat#start", new HttpRequestException("reset"))
            .Answer("get_live_chat#other", Pages.Chat("other", Fixtures.Message("m0")))
            .Answer("get_live_chat#again", Pages.Chat("again", Fixtures.Message("m1")));

        rig.Client.Start(ClientRig.Source);
        ChatReceivedEventArgs first = await rig.Events.WaitForAsync<ChatReceivedEventArgs>(Token);

        Assert.AreEqual("m1", first.ChatItem.Id);
        Assert.HasCount(1, rig.Events.All<LivestreamStartedEventArgs>());
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_ChannelThatDoesNotExist_Fails()
    {
        await using ClientRig rig = Rig();

        rig.Client.Start(ClientRig.Source);
        ChatStoppedEventArgs stopped = await rig.Events.WaitForAsync<ChatStoppedEventArgs>(Token);

        Assert.AreEqual(
            LiveChatFailure.ChannelNotFound,
            Assert.IsInstanceOfType<LiveChatException>(stopped.Error).Failure
        );
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_WithoutFollowing_EndsWhereTheStreamDoes()
    {
        await using ClientRig rig = Rig(new());
        _ = rig
            .YouTube.Answer(Streams, Pages.Streams(("live", StreamStatus.Live)))
            .Answer("watch?v=live", Pages.Watch("live"))
            .Answer(ClientRig.Chat, Pages.Chat(next: null));

        rig.Client.Start(ClientRig.Source);

        Assert.AreEqual(
            ChatStopReason.StreamEnded,
            (await rig.Events.WaitForAsync<ChatStoppedEventArgs>(Token)).Reason
        );
    }

    private ClientRig Rig(YTLiveChatOptions? options = null) =>
        new(TestContext, options ?? new YTLiveChatOptions { FollowChannel = true });

    private async Task WaitForCountAsync<T>(ClientRig rig, int count)
        where T : EventArgs =>
        _ = await rig.Events.WaitForAsync<T>(Token, _ => rig.Events.All<T>().Count >= count);
}
