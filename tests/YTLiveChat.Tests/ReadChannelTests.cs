using System.Net;
using System.Text.Json;
using YTLiveChat.Tests.TestData;

namespace YTLiveChat.Tests;

/// <summary>Reads a channel's pages, and what every request carries.</summary>
[TestClass]
public sealed class ReadChannelTests
{
    public required TestContext TestContext { get; init; }

    private CancellationToken Token => TestContext.CancellationToken;

    [TestMethod]
    public async Task GetChannelInfoAsync_ById_AsksForThePageInEnglishAndUtc()
    {
        await using ClientRig rig = new(TestContext);
        _ = rig.YouTube.Answer("channel/UCchannel000000000000001", Fixtures.Text("channel.html"));

        ChannelInfo? channel = await rig.Client.GetChannelInfoAsync(
            LiveChatSource.FromChannelId("UCchannel000000000000001"),
            Token
        );

        Assert.IsNotNull(channel);
        Assert.AreEqual("@channel", channel.Handle);
        HttpRequestMessage request = rig.YouTube.Messages.Single();
        Assert.IsNotNull(request.RequestUri);
        Assert.AreEqual("?hl=en", request.RequestUri.Query);
        Assert.AreEqual(
            "SOCS=CAI; PREF=hl=en&tz=UTC",
            request.Headers.GetValues("Cookie").Single()
        );
    }

    [TestMethod]
    public async Task GetChannelInfoAsync_NoSuchChannel_IsNull()
    {
        await using ClientRig rig = new(TestContext);

        Assert.IsNull(await rig.Client.GetChannelInfoAsync(ClientRig.Source, Token));
    }

    [TestMethod]
    public async Task GetStreamsAsync_ListsTheTab()
    {
        await using ClientRig rig = new(TestContext);
        _ = rig.YouTube.Answer(
            "@channel/streams",
            Pages.Streams(("live", StreamStatus.Live), ("past", StreamStatus.Past))
        );

        IReadOnlyList<StreamInfo> streams = await rig.Client.GetStreamsAsync(
            ClientRig.Source,
            Token
        );

        Assert.AreSequenceEqual(["live", "past"], streams.Select(static s => s.VideoId));
    }

    [TestMethod]
    public async Task GetStreamsAsync_NoSuchChannel_Throws()
    {
        await using ClientRig rig = new(TestContext);

        LiveChatException error = await Assert.ThrowsExactlyAsync<LiveChatException>(() =>
            rig.Client.GetStreamsAsync(ClientRig.Source, Token)
        );

        Assert.AreEqual(LiveChatFailure.ChannelNotFound, error.Failure);
    }

    [TestMethod]
    public async Task GetStreamsAsync_AVideo_IsRefused()
    {
        await using ClientRig rig = new(TestContext);

        _ = await Assert.ThrowsExactlyAsync<ArgumentException>(() =>
            rig.Client.GetStreamsAsync(LiveChatSource.FromVideoId("video"), Token)
        );
    }

    [TestMethod]
    public async Task GetStreamsAsync_LimitedAddress_ThrowsAsSuch()
    {
        await using ClientRig rig = new(TestContext);
        _ = rig.YouTube.Answer("@channel/streams", HttpStatusCode.TooManyRequests);

        _ = await Assert.ThrowsExactlyAsync<RateLimitedException>(() =>
            rig.Client.GetStreamsAsync(ClientRig.Source, Token)
        );
    }

    [TestMethod]
    public async Task GetStreamDetailsAsync_AChannel_IsItsStreamOrNull()
    {
        await using ClientRig rig = new(TestContext);
        _ = rig.YouTube.Answer("@channel/live", Pages.NoStream, Fixtures.Text("watch-live.html"));

        Assert.IsNull(await rig.Client.GetStreamDetailsAsync(ClientRig.Source, Token));
        StreamDetails? details = await rig.Client.GetStreamDetailsAsync(ClientRig.Source, Token);
        Assert.IsNotNull(details);
        Assert.AreEqual("video", details.VideoId);
    }

    [TestMethod]
    public async Task GetStreamMetadataAsync_IsOneRequestWithoutAPage()
    {
        await using ClientRig rig = new(TestContext);
        _ = rig.YouTube.Answer("updated_metadata", Fixtures.Text("metadata-live.json"));

        StreamMetadataItem metadata = await rig.Client.GetStreamMetadataAsync("video", Token);

        Assert.AreEqual(2310L, metadata.ViewerCount);
        Assert.HasCount(1, rig.YouTube.Requests);
        Assert.AreEqual("video", rig.YouTube.Bodies.Single().GetProperty("videoId").GetString());
    }

    [TestMethod]
    [Timeout(20_000, CooperativeCancellation = true)]
    public async Task Start_ApiRequests_NameKeyClientAndLanguage()
    {
        await using ClientRig rig = new(TestContext);
        _ = rig
            .YouTube.Answer("watch?v=video", Pages.Watch("video"))
            .Answer(ClientRig.Chat, Pages.Chat(next: null));

        await foreach (
            ChatItem _ in rig.Client.StreamChatItemsAsync(
                LiveChatSource.FromVideoId("video"),
                Token
            )
        )
        {
            Assert.Fail("The chat is empty.");
        }

        Uri? uri = rig.YouTube.Messages.Last().RequestUri;
        Assert.AreEqual(
            new Uri(
                "https://www.youtube.com/youtubei/v1/live_chat/get_live_chat?key=key&prettyPrint=false"
            ),
            uri
        );
        JsonElement client = rig
            .YouTube.Bodies.Single()
            .GetProperty("context")
            .GetProperty("client");
        Assert.AreEqual("WEB", client.GetProperty("clientName").GetString());
        Assert.AreEqual("2.0", client.GetProperty("clientVersion").GetString());
        Assert.AreEqual("en", client.GetProperty("hl").GetString());
    }
}
