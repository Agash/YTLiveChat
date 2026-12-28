using YTLiveChat.Reading;
using YTLiveChat.Tests.TestData;

namespace YTLiveChat.Tests.Reading;

[TestClass]
public sealed class BannerReaderTests
{
    [TestMethod]
    public void Read_PinnedMessage_CarriesTheMessageAndWhoPinnedIt()
    {
        PinnedMessageBannerItem pinned = Read<PinnedMessageBannerItem>(BannerSamples.Pinned);

        Assert.AreEqual("PINNED_ACTION_ID_01", pinned.ActionId);
        Assert.AreEqual("Pinned by @channel6", pinned.PinnedBy);
        Assert.AreEqual("PINNED_TEXT_ID_01", pinned.Item.Id);
        Assert.AreEqual("@channel6", pinned.Item.Author.Name);
        Assert.AreEqual("Pinned message body", pinned.Item.Message.ToPlainText());
        Assert.IsTrue(pinned.Item.Author.IsVerified);
        Assert.IsFalse(pinned.Item.Author.IsOwner);
    }

    [TestMethod]
    public void Read_PinnedMessageOfTheOwner_HasBadgesAndEmoji()
    {
        PinnedMessageBannerItem pinned = Read<PinnedMessageBannerItem>(BannerSamples.PinnedByOwner);

        Assert.IsTrue(pinned.Item.Author.IsOwner);
        Assert.IsTrue(pinned.Item.Author.IsVerified);
        Assert.HasCount(4, pinned.Item.Message);
        Assert.HasCount(3, pinned.Item.Message.OfType<EmojiPart>());
    }

    [TestMethod]
    public void Read_Redirect_NamesTheChannelAndItsStream()
    {
        RedirectBannerItem redirect = Read<RedirectBannerItem>(BannerSamples.RedirectGoNow);

        Assert.AreEqual("token-11", redirect.ActionId);
        Assert.AreEqual("@channel1", redirect.ChannelHandle);
        Assert.AreEqual("video-00002", redirect.VideoId);
        Assert.IsNotNull(redirect.ChannelPhoto);
        Assert.HasCount(2, redirect.Message);
        Assert.AreEqual(
            "video-00001",
            Read<RedirectBannerItem>(BannerSamples.RedirectWithVideo).VideoId
        );
    }

    [TestMethod]
    public void Read_Raid_NamesTheChannelItCameFrom()
    {
        Assert.AreEqual(
            "@channel2",
            Read<RaidBannerItem>(BannerSamples.RaidWithTimeout).ChannelHandle
        );
        Assert.AreEqual("@channel3", Read<RaidBannerItem>(BannerSamples.Raid).ChannelHandle);
    }

    [TestMethod]
    public void Read_ChatSummary_KeepsTheLayoutOfTheText()
    {
        ChatSummaryBannerItem summary = Read<ChatSummaryBannerItem>(BannerSamples.ChatSummary);

        Assert.AreEqual("token-7", summary.SummaryId);
        TextPart[] parts = [.. summary.Message.Cast<TextPart>()];
        Assert.HasCount(5, parts);
        Assert.AreEqual("Chat summary", parts[0].Text);
        Assert.IsTrue(parts[0].Bold);
        Assert.AreEqual("\n", parts[1].Text);
        Assert.IsTrue(parts[2].IsDeemphasized);
        Assert.Contains("happy birthday", parts[4].Text);
    }

    [TestMethod]
    public void Read_CallForQuestions_NamesTheCreator()
    {
        CallForQuestionsBannerItem questions = Read<CallForQuestionsBannerItem>(
            """
            {"addBannerToLiveChatCommand":{"bannerRenderer":{"liveChatBannerRenderer":{"actionId":"b1","contents":
            {"liveChatCallForQuestionsRenderer":{"creatorAuthorName":{"simpleText":"@host"},
            "featureLabel":{"simpleText":"Q&A"},"questionMessage":{"runs":[{"text":"Ask me anything"}]}}}}}}}
            """
        );

        Assert.AreEqual("@host", questions.CreatorHandle);
        Assert.AreEqual("Ask me anything", questions.Message.ToPlainText());
        Assert.AreEqual("Q&A", questions.FeatureLabel);
    }

    [TestMethod]
    public void Read_OtherAction_IsNoBanner() =>
        Assert.IsNull(BannerReader.Read(Fixtures.Action(MessageSamples.Removed), Fixtures.Now));

    private static T Read<T>(string action)
        where T : BannerItem =>
        Assert.IsInstanceOfType<T>(BannerReader.Read(Fixtures.Action(action), Fixtures.Now));
}
