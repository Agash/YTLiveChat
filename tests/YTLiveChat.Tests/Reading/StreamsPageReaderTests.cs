using YTLiveChat.Reading;
using YTLiveChat.Tests.TestData;

namespace YTLiveChat.Tests.Reading;

[TestClass]
public sealed class StreamsPageReaderTests
{
    [TestMethod]
    public void Read_DataInAnElement_HasTheSameStreams()
    {
        const string Variable = "var ytInitialData = ";
        string page = Fixtures.Text("streams.html");
        int start = page.IndexOf(Variable, StringComparison.Ordinal);
        int end = page.IndexOf(";</script>", start, StringComparison.Ordinal);
        string json = page[(start + Variable.Length)..end];

        IReadOnlyList<StreamInfo> streams = StreamsPageReader.Read(
            System.Text.Encoding.UTF8.GetBytes(
                $$"""
                <script id="yt-initial-data" type="application/json" nonce="x">{{json}}</script>
                <script>window['ytInitialData'] = JSON.parse(ytDataEl.textContent);</script>
                """
            )
        );

        Assert.AreSequenceEqual(Read("streams.html"), streams);
    }

    [TestMethod]
    public void Read_PageWithoutData_Throws()
    {
        LiveChatException exception = Assert.ThrowsExactly<LiveChatException>(static () =>
            StreamsPageReader.Read("<html></html>"u8)
        );

        Assert.AreEqual(LiveChatFailure.UnexpectedAnswer, exception.Failure);
    }

    [TestMethod]
    public void Read_Tab_HasEveryKindOfStream()
    {
        IReadOnlyList<StreamInfo> streams = Read("streams.html");

        Assert.AreSequenceEqual(
            ["soon", "live", "past", "members-only"],
            streams.Select(static s => s.VideoId)
        );
        Assert.IsTrue(streams.All(static s => s is { Title.Length: > 0, ThumbnailUrl: not null }));
        Assert.IsTrue(
            streams[0]
                is {
                    Status: StreamStatus.Upcoming,
                    ViewerCount: 69,
                    ViewCount: null,
                    Duration: null,
                    PublishedTimeText: null,
                }
        );
        Assert.AreEqual(
            new DateTimeOffset(2026, 12, 29, 12, 0, 0, TimeSpan.Zero),
            streams[0].ScheduledAt
        );
        Assert.IsTrue(
            streams[1]
                is {
                    Status: StreamStatus.Live,
                    ViewerCount: 12_000,
                    ViewCount: null,
                    ScheduledAt: null
                }
        );
        Assert.IsTrue(
            streams[2]
                is {
                    Status: StreamStatus.Past,
                    ViewCount: 224_000,
                    ViewerCount: null,
                    PublishedTimeText: "Streamed 4d ago",
                }
        );
        Assert.AreEqual(new TimeSpan(0, 19, 48), streams[2].Duration);
        // The tab shows no views for a stream for members.
        Assert.IsTrue(
            streams[3]
                is { Status: StreamStatus.Past, ViewCount: null, PublishedTimeText: not null }
        );
    }

    [TestMethod]
    [DataRow("streams-german.html", DisplayName = "Another language")]
    [DataRow("streams-video-renderer.html", DisplayName = "The older form")]
    public void Read_OtherPage_HasTheStates(string page)
    {
        IReadOnlyList<StreamInfo> streams = Read(page);

        Assert.AreSequenceEqual(["soon", "live", "past"], streams.Select(static s => s.VideoId));
        Assert.AreSequenceEqual(
            [StreamStatus.Upcoming, StreamStatus.Live, StreamStatus.Past],
            streams.Select(static s => s.Status)
        );
        Assert.IsNotNull(streams[2].Duration);
    }

    [TestMethod]
    public void Read_OlderForm_HasTheStart() =>
        Assert.AreEqual(
            DateTimeOffset.FromUnixTimeSeconds(1798123500),
            Read("streams-video-renderer.html")[0].ScheduledAt
        );

    private static IReadOnlyList<StreamInfo> Read(string file) =>
        StreamsPageReader.Read(Fixtures.Bytes(file));
}
