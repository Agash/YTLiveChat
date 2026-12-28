using System.Text;
using YTLiveChat.Reading;
using YTLiveChat.Tests.TestData;

namespace YTLiveChat.Tests.Reading;

[TestClass]
public sealed class WatchPageTests
{
    [TestMethod]
    [DataRow("watch-live.html", true)]
    [DataRow("watch-scheduled.html", false)]
    public void Read_Stream_HasChatAndState(string file, bool isLive)
    {
        var page = WatchPage.Read(Fixtures.Bytes(file), requestedVideo: null);

        Assert.AreEqual("video", page.VideoId);
        Assert.AreEqual(isLive, page.IsBroadcasting);
        Assert.IsFalse(page.IsReplay);
        Assert.AreEqual("UCchannel00000000000001", page.ChannelId);
        Assert.StartsWith("token-", page.Continuation);
        Assert.AreEqual("key", page.Settings.ApiKey);
        Assert.AreEqual("2.0", page.Settings.ClientVersion);
    }

    [TestMethod]
    public void Read_SignInCheck_StillHasTheChat()
    {
        // Served to an address of a data center.
        var page = WatchPage.Read(Fixtures.Bytes("watch-sign-in-check.html"), requestedVideo: null);

        Assert.AreEqual("video", page.VideoId);
        Assert.AreEqual("UCchannel00000000000001", page.ChannelId);
        Assert.IsTrue(page.IsBroadcasting);
    }

    [TestMethod]
    [DataRow("watch-chat-disabled.html", LiveChatFailure.ChatDisabled)]
    [DataRow("watch-members-only.html", LiveChatFailure.MembersOnly)]
    [DataRow("channel.html", LiveChatFailure.NoStream)]
    public void Read_StreamWithoutChat_TellsWhy(string file, LiveChatFailure failure) =>
        AssertFails(failure, Fixtures.Bytes(file));

    [TestMethod]
    [DataRow("""{"playabilityStatus":{"status":"UNPLAYABLE"}}""", LiveChatFailure.Unplayable)]
    [DataRow("""{"playabilityStatus":{"status":"ERROR"}}""", LiveChatFailure.VideoUnavailable)]
    [DataRow(
        """{"playabilityStatus":{"status":"LOGIN_REQUIRED"}}""",
        LiveChatFailure.SignInRequired
    )]
    [DataRow(
        """{"microformat":{"playerMicroformatRenderer":{"liveBroadcastDetails":{"endTimestamp":"2026-12-01T00:00:00Z"}}}}""",
        LiveChatFailure.StreamEnded
    )]
    [DataRow("""{"playabilityStatus":{"status":"OK"}}""", LiveChatFailure.NoStream)]
    public void Read_VideoWithoutChat_TellsWhy(string player, LiveChatFailure failure) =>
        AssertFails(
            failure,
            Encoding.UTF8.GetBytes(
                $$$"""
                <script>var ytInitialPlayerResponse = {{{player}}};</script>
                <script>var ytInitialData = {"currentVideoEndpoint":{"watchEndpoint":{"videoId":"video"}} };</script>
                """
            )
        );

    [TestMethod]
    [DataRow("Apr 24, 2005", LiveChatFailure.NoStream)]
    [DataRow("Streamed live on Nov 15, 2026", LiveChatFailure.StreamEnded)]
    [DataRow("Premiered Nov 15, 2026", LiveChatFailure.StreamEnded)]
    [DataRow("Started streaming 2 hours ago", LiveChatFailure.SignInRequired)]
    [DataRow("Scheduled for Jan 1, 2027", LiveChatFailure.SignInRequired)]
    public void Read_NoChatBehindSignInCheck_GoesByTheDate(string date, LiveChatFailure failure) =>
        AssertFails(
            failure,
            Encoding.UTF8.GetBytes(
                """
                <script>var ytInitialPlayerResponse = {"playabilityStatus":{"status":"LOGIN_REQUIRED"}};</script>
                <script>var ytInitialData = {"currentVideoEndpoint":{"watchEndpoint":{"videoId":"video"}},"contents":{"twoColumnWatchNextResults":{"results":{"results":{"contents":[{"videoPrimaryInfoRenderer":{"dateText":{"simpleText":"DATE"}}}]}}}}};</script>
                """.Replace("DATE", date, StringComparison.Ordinal)
            )
        );

    [TestMethod]
    [DataRow("<html></html>")]
    [DataRow("""<form action="https://consent.youtube.com/save"></form>""")]
    public void Read_PageWithoutData_IsUnexpected(string page) =>
        AssertFails(LiveChatFailure.UnexpectedAnswer, Encoding.UTF8.GetBytes(page));

    [TestMethod]
    public void Read_PageWithoutKey_IsUnexpected() =>
        AssertFails(
            LiveChatFailure.UnexpectedAnswer,
            Encoding.UTF8.GetBytes(
                Pages.Watch("video").Replace("INNERTUBE_API_KEY", "OTHER", StringComparison.Ordinal)
            )
        );

    [TestMethod]
    public void Read_PastStream_IsAReplay()
    {
        var page = WatchPage.Read(Fixtures.Bytes("watch-past.html"), "video");

        Assert.IsTrue(page.IsReplay);
        Assert.IsFalse(page.IsBroadcasting);
        Assert.AreEqual("video", page.VideoId);
    }

    [TestMethod]
    [DataRow("""window["ytInitialData"] = {"a":1}""")]
    [DataRow("""if (ytInitialData) { } var ytInitialData={"a":1};""")]
    public void InitialDataReader_EitherForm_StartsAtTheObject(string page)
    {
        System.Text.Json.Utf8JsonReader reader = PageContent.InitialDataReader(
            Encoding.UTF8.GetBytes(page)
        );

        Assert.IsTrue(reader.Read() && reader.Read());
        Assert.AreEqual("a", reader.GetString());
    }

    private static void AssertFails(LiveChatFailure failure, byte[] page) =>
        Assert.AreEqual(
            failure,
            Assert
                .ThrowsExactly<LiveChatException>(() => WatchPage.Read(page, requestedVideo: null))
                .Failure
        );
}
