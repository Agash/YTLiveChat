namespace YTLiveChat.Tests;

[TestClass]
public sealed class LiveChatSourceTests
{
    [TestMethod]
    [DataRow("@NASA", "@NASA", null, null)]
    [DataRow("https://www.youtube.com/@NASA/live", "@NASA", null, null)]
    [DataRow("UCSJ4gkVC6NrvII8umztf0Ow", null, "UCSJ4gkVC6NrvII8umztf0Ow", null)]
    [DataRow(
        "https://www.youtube.com/channel/UCSJ4gkVC6NrvII8umztf0Ow/streams",
        null,
        "UCSJ4gkVC6NrvII8umztf0Ow",
        null
    )]
    [DataRow("4t4AQ15yj1M", null, null, "4t4AQ15yj1M")]
    [DataRow("https://www.youtube.com/watch?v=4t4AQ15yj1M&t=10s", null, null, "4t4AQ15yj1M")]
    [DataRow("https://youtu.be/4t4AQ15yj1M?si=x", null, null, "4t4AQ15yj1M")]
    [DataRow("https://www.youtube.com/live/4t4AQ15yj1M", null, null, "4t4AQ15yj1M")]
    public void Parse_LinkOrName_IsTheSource(
        string text,
        string? handle,
        string? channelId,
        string? videoId
    )
    {
        var source = LiveChatSource.Parse(text);

        Assert.AreEqual(handle, source.Handle);
        Assert.AreEqual(channelId, source.ChannelId);
        Assert.AreEqual(videoId, source.VideoId);
        Assert.AreEqual(videoId is null, source.IsChannel);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("https://example.com/watch?v=4t4AQ15yj1M")]
    [DataRow("https://www.youtube.com/feed/subscriptions")]
    public void TryParse_AnythingElse_IsFalse(string text) =>
        Assert.IsFalse(LiveChatSource.TryParse(text, out _));

    [TestMethod]
    public void FromHandle_WithoutTheSign_AddsIt() =>
        Assert.AreEqual(LiveChatSource.FromHandle("@NASA"), LiveChatSource.FromHandle("NASA"));
}
