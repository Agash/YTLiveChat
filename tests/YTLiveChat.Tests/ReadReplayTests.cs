using System.Text.Json;
using YTLiveChat.Reading;
using YTLiveChat.Tests.TestData;
using YTLiveChat.Wire;

namespace YTLiveChat.Tests;

/// <summary>
/// Reads the chat replay of a past stream: the watch page, the replay page and one page of the API.
/// </summary>
[TestClass]
public sealed class ReadReplayTests
{
    private const string Video = "video";
    private const string Api = "get_live_chat_replay";

    public required TestContext TestContext { get; init; }

    private CancellationToken Token => TestContext.CancellationToken;

    [TestMethod]
    public async Task StreamChatReplayAsync_EveryMessage_ReadsTheSecondViewInOrder()
    {
        await using ClientRig rig = Rig();

        List<ReplayChatItem> items = await ReadAsync(rig, from: null);

        string? view = PageContent
            .InitialData(Fixtures.Bytes("replay-page.html"), WireJson.Default.ChatResponse)
            ?.ContinuationContents?.LiveChatContinuation?.Header?.LiveChatHeaderRenderer?.ViewSelector?.SortFilterSubMenuRenderer?.SubMenuItems?[
                1
            ].Continuation?.ReloadContinuationData?.Continuation;
        JsonElement[] bodies = [.. rig.YouTube.Bodies];
        Assert.HasCount(2, bodies);
        Assert.AreEqual(view, bodies[0].GetProperty("continuation").GetString());
        Assert.AreEqual(0, OffsetOf(bodies[0]));
        Assert.IsGreaterThanOrEqualTo(5_981_623, OffsetOf(bodies[1]));
        Assert.IsTrue(items.Exists(static i => i.ChatItem?.Superchat?.Sticker is not null));
        Assert.IsTrue(
            items.Exists(static i =>
                i.VideoOffset == TimeSpan.FromMilliseconds(5_968_286)
                && i.ChatItem?.Message.Count > 0
            )
        );
    }

    [TestMethod]
    public async Task StreamChatReplayAsync_FromAPlace_SkipsWhatIsEarlier()
    {
        await using ClientRig rig = Rig();
        var from = TimeSpan.FromMilliseconds(5_968_700);

        List<ReplayChatItem> items = await ReadAsync(rig, from);

        Assert.AreEqual((int)from.TotalMilliseconds, OffsetOf(rig.YouTube.Bodies.First()));
        Assert.IsNotEmpty(items);
        Assert.IsTrue(items.TrueForAll(i => i.VideoOffset >= from));
    }

    [TestMethod]
    public async Task StreamChatReplayAsync_LiveStream_HasNoReplay()
    {
        await using ClientRig rig = new(TestContext);
        _ = rig.YouTube.Answer($"watch?v={Video}", Pages.Watch(Video));

        LiveChatException error = await Assert.ThrowsExactlyAsync<LiveChatException>(() =>
            ReadAsync(rig, from: null)
        );

        Assert.AreEqual(LiveChatFailure.NoReplay, error.Failure);
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_PastStream_FailsAsEnded()
    {
        await using ClientRig rig = Rig();

        rig.Client.Start(LiveChatSource.FromVideoId(Video));
        Events.ChatStoppedEventArgs stopped =
            await rig.Events.WaitForAsync<Events.ChatStoppedEventArgs>(Token);

        Assert.AreEqual(
            LiveChatFailure.StreamEnded,
            Assert.IsInstanceOfType<LiveChatException>(stopped.Error).Failure
        );
    }

    private static int OffsetOf(JsonElement body) =>
        int.Parse(
            body.GetProperty("currentPlayerState").GetProperty("playerOffsetMs").GetString()
                ?? string.Empty,
            System.Globalization.CultureInfo.InvariantCulture
        );

    private ClientRig Rig()
    {
        ClientRig rig = new(TestContext);
        _ = rig
            .YouTube.Answer($"watch?v={Video}", Fixtures.Text("watch-past.html"))
            .Answer("live_chat_replay", Fixtures.Text("replay-page.html"))
            .Answer(Api, Fixtures.Text("replay-answer.json"), Pages.Chat(next: null));
        return rig;
    }

    private async Task<List<ReplayChatItem>> ReadAsync(ClientRig rig, TimeSpan? from)
    {
        List<ReplayChatItem> items = [];
        await foreach (ReplayChatItem item in rig.Client.StreamChatReplayAsync(Video, from, Token))
        {
            items.Add(item);
        }

        return items;
    }
}
