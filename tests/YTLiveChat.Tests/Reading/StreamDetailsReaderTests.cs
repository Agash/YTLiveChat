using System.Text;
using YTLiveChat.Reading;
using YTLiveChat.Tests.TestData;

namespace YTLiveChat.Tests.Reading;

[TestClass]
public sealed class StreamDetailsReaderTests
{
    [TestMethod]
    public void Read_LiveStream_HasEverything()
    {
        StreamDetails details = Read("watch-live.html");

        Assert.AreEqual("video", details.VideoId);
        Assert.AreEqual(StreamStatus.Live, details.Status);
        Assert.AreEqual("A stream", details.Title);
        Assert.AreEqual("UCchannel00000000000001", details.ChannelId);
        Assert.AreEqual("A Channel", details.ChannelTitle);
        Assert.AreEqual("@channel", details.ChannelHandle);
        Assert.AreEqual("Gaming", details.Category);
        Assert.AreSequenceEqual(["first tag", "second tag"], details.Tags);
        Assert.AreEqual(5516L, details.ViewerCount);
        Assert.AreEqual(7870L, details.ViewCount);
        Assert.AreEqual(2069L, details.LikeCount);
        Assert.AreEqual(
            new DateTimeOffset(2026, 2, 17, 11, 58, 3, TimeSpan.Zero),
            details.StartedAt
        );
        Assert.IsNull(details.ScheduledAt);
        Assert.IsNull(details.EndedAt);
        Assert.IsNull(details.Duration);
        Assert.IsNotNull(details.ThumbnailUrl);
        Assert.IsNotNull(details.Description);
        Assert.IsNull(details.ChatFailure);
        Assert.IsFalse(details.IsMembersOnly);
    }

    [TestMethod]
    public void Read_ScheduledStream_HasItsStartAndWhoWaits()
    {
        StreamDetails details = Read("watch-scheduled.html");

        Assert.AreEqual(StreamStatus.Upcoming, details.Status);
        Assert.AreEqual(
            new DateTimeOffset(2026, 2, 17, 12, 45, 0, TimeSpan.Zero),
            details.ScheduledAt
        );
        Assert.IsNull(details.StartedAt);
        Assert.AreEqual(1007L, details.ViewerCount);
        Assert.AreEqual(781L, details.LikeCount);
    }

    [TestMethod]
    public void Read_StreamForMembers_TellsSoAndWhyTheChatIsClosed()
    {
        StreamDetails details = Read("watch-members-only.html");

        Assert.IsTrue(details.IsMembersOnly);
        Assert.AreEqual(StreamStatus.Live, details.Status);
        Assert.AreEqual(LiveChatFailure.MembersOnly, details.ChatFailure);
        Assert.AreEqual(1525L, details.LikeCount);
        Assert.IsNull(details.ViewerCount);
    }

    [TestMethod]
    public void Read_SignInCheck_HasWhatRemains()
    {
        StreamDetails details = Read("watch-sign-in-check.html");

        Assert.AreEqual(StreamStatus.Live, details.Status);
        Assert.AreEqual(4005L, details.ViewerCount);
        Assert.AreEqual("UCchannel00000000000001", details.ChannelId);
        Assert.IsNull(details.LikeCount);
    }

    [TestMethod]
    [DataRow("Started streaming 5 minutes ago", true, StreamStatus.Live)]
    [DataRow("Premiere in progress. Started 5 minutes ago", true, StreamStatus.Live)]
    [DataRow("Scheduled for Dec 30, 2026", true, StreamStatus.Upcoming)]
    [DataRow("Premieres Dec 30, 2026", true, StreamStatus.Upcoming)]
    [DataRow("Streamed live on Nov 15, 2026", false, StreamStatus.Past)]
    [DataRow("Nov 15, 2026", false, null)]
    public void Read_PageWithoutThePlayer_TakesTheStateFromTheDateLine(
        string date,
        bool countsViewers,
        StreamStatus? status
    )
    {
        StreamDetails? details = StreamDetailsReader.Read(
            Encoding.UTF8.GetBytes(
                $$$"""
                <script>var ytInitialData = {"currentVideoEndpoint":{"watchEndpoint":{"videoId":"video"}},"contents":
                {"twoColumnWatchNextResults":{"results":{"results":{"contents":[{"videoPrimaryInfoRenderer":{
                "title":{"runs":[{"text":"A title"}]},"dateText":{"simpleText":"{{{date}}}"},"viewCount":
                {"videoViewCountRenderer":{"isLive":{{{(
                    countsViewers ? "true" : "false"
                )}}},"originalViewCount":"7"}}
                }}]}} }} };</script>
                """
            ),
            requestedVideo: null
        );

        Assert.IsNotNull(details);
        Assert.AreEqual("A title", details.Title);
        Assert.AreEqual(status, details.Status);
        Assert.AreEqual(countsViewers ? 7L : null, details.ViewerCount);
        Assert.AreEqual(countsViewers ? null : 7L, details.ViewCount);
    }

    [TestMethod]
    public void Read_VideoThatIsGone_ThrowsTheReason() =>
        Assert.AreEqual(
            LiveChatFailure.VideoUnavailable,
            Assert
                .ThrowsExactly<LiveChatException>(static () =>
                    StreamDetailsReader.Read(
                        """
                        <script>var ytInitialPlayerResponse = {"playabilityStatus":{"status":"ERROR"}};</script>
                        <script>var ytInitialData = {"contents":{}};</script>
                        """u8,
                        "video"
                    )
                )
                .Failure
        );

    [TestMethod]
    public void Read_ChannelWithoutAStream_IsNull() =>
        Assert.IsNull(
            StreamDetailsReader.Read(Fixtures.Bytes("channel.html"), requestedVideo: null)
        );

    private static StreamDetails Read(string file)
    {
        StreamDetails? details = StreamDetailsReader.Read(
            Fixtures.Bytes(file),
            requestedVideo: null
        );
        Assert.IsNotNull(details);
        return details;
    }
}
