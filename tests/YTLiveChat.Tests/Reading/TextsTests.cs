using YTLiveChat.Reading;

namespace YTLiveChat.Tests.Reading;

[TestClass]
public sealed class TextsTests
{
    [TestMethod]
    [DataRow(4294901760L, "FF0000")]
    [DataRow(4278255360L, "00FF00")]
    [DataRow(4294967295L, "FFFFFF")]
    [DataRow(-16776961L, "0000FF")]
    [DataRow(1379998L, "150E9E")]
    [DataRow(0L, "000000")]
    [DataRow(null, null)]
    public void ToHexColor_ArgbNumber_IsItsColor(long? color, string? expected) =>
        Assert.AreEqual(expected, Texts.ToHexColor(color));

    [TestMethod]
    [DataRow(
        "https://www.youtube.com/redirect?event=live_chat&redir_token=x&q=https%3A%2F%2Fexample.com%2Fa%3Fb%3Dc",
        "https://example.com/a?b=c"
    )]
    [DataRow("/hashtag/minecraft", "https://www.youtube.com/hashtag/minecraft")]
    [DataRow("/watch?v=4t4AQ15yj1M", "https://www.youtube.com/watch?v=4t4AQ15yj1M")]
    public void ToParts_Link_HasWhereItLeads(string address, string expected)
    {
        ChatItem item = TestData.Fixtures.ChatItem(
            "liveChatTextMessageRenderer",
            $$$$"""
            {"id":"x","message":{"runs":[{"text":"example.com/...","navigationEndpoint":
            {"commandMetadata":{"webCommandMetadata":{"url":"{{{{address}}}}"}}} }]}}
            """
        );

        Assert.AreEqual(new Uri(expected), ((TextPart)item.Message.Single()).Url);
    }

    [TestMethod]
    [DataRow("//yt3.ggpht.com/a.png", "https://yt3.ggpht.com/a.png")]
    [DataRow("https://yt3.ggpht.com/a.png", "https://yt3.ggpht.com/a.png")]
    [DataRow("relative", null)]
    [DataRow("file:///C:/x.png", null)]
    [DataRow("javascript:alert(1)", null)]
    [DataRow(null, null)]
    public void ToUri_Address_IsAbsoluteOrNull(string? address, string? expected) =>
        Assert.AreEqual(expected is null ? null : new Uri(expected), Texts.ToUri(address));
}
