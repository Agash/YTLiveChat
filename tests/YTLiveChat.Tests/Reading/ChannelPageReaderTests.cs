using YTLiveChat.Reading;
using YTLiveChat.Tests.TestData;

namespace YTLiveChat.Tests.Reading;

[TestClass]
public sealed class ChannelPageReaderTests
{
    [TestMethod]
    [DataRow(
        "channel.html",
        "1.25 million subscribers",
        1_250_000L,
        1_400L,
        DisplayName = "One text for both counts"
    )]
    [DataRow(
        "channel-separate-counts.html",
        "1.24M subscribers",
        1_240_000L,
        1_300L,
        DisplayName = "One text each"
    )]
    public void Read_EnglishPage_HasProfileAndCounts(
        string page,
        string text,
        long subscribers,
        long videos
    )
    {
        ChannelInfo? channel = ChannelPageReader.Read(Fixtures.Bytes(page));

        Assert.IsNotNull(channel);
        Assert.AreEqual("UCchannel00000000000001", channel.ChannelId);
        Assert.AreEqual("@channel", channel.Handle);
        Assert.AreEqual("A Channel", channel.Title);
        Assert.AreEqual(text, channel.SubscriberCountText);
        Assert.AreEqual(subscribers, channel.SubscriberCount);
        Assert.AreEqual(videos, channel.VideoCount);
        Assert.IsTrue(channel.IsOfficialArtist);
        Assert.IsFalse(channel.IsVerified);
        Assert.IsNotNull(channel.AvatarUrl);
        Assert.IsNotNull(channel.BannerUrl);
    }

    [TestMethod]
    public void Read_OtherLanguage_HasTheProfileWithoutCounts()
    {
        ChannelInfo? channel = ChannelPageReader.Read(Fixtures.Bytes("channel-german.html"));

        Assert.IsNotNull(channel);
        Assert.AreEqual("A Channel", channel.Title);
        Assert.IsNull(channel.SubscriberCount);
    }

    [TestMethod]
    public void Read_PageWithoutAChannel_IsNull() =>
        Assert.IsNull(ChannelPageReader.Read("<script>var ytInitialData = {};</script>"u8));
}
