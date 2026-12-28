using YTLiveChat.Reading;
using YTLiveChat.Tests.TestData;

namespace YTLiveChat.Tests.Reading;

[TestClass]
public sealed class NoticeReaderTests
{
    [TestMethod]
    public void ReadEngagement_RecordedNotices_HaveTheirKindAndLink()
    {
        (string Json, EngagementMessageType Type, string? Link, string Text)[] cases =
        [
            (
                NoticeSamples.SubscribersOnly,
                EngagementMessageType.SubscribersOnly,
                "https://support.google.com/youtube/?p=subs_only_chat_viewer&hl=en",
                "5 minutes"
            ),
            (
                NoticeSamples.SubscribersOnlyFor20Minutes,
                EngagementMessageType.SubscribersOnly,
                "https://support.google.com/youtube/?p=subs_only_chat_viewer&hl=en",
                "20 minutes"
            ),
            (
                NoticeSamples.Guidelines,
                EngagementMessageType.CommunityGuidelines,
                "https://support.google.com/youtube/answer/2853856?hl=en#safe",
                "community guidelines"
            ),
            (
                NoticeSamples.PollResult,
                EngagementMessageType.PollResult,
                null,
                "A (70%)\nB (30%)\n\nPoll complete: 1.3K votes"
            ),
            (
                NoticeSamples.PollResultWithQuestion,
                EngagementMessageType.PollResult,
                null,
                "A or B?\nB (53%)\nA (47%)\n\nPoll complete: 1.9K votes"
            ),
        ];
        foreach ((string json, EngagementMessageType type, string? link, string text) in cases)
        {
            EngagementItem? notice = NoticeReader.ReadEngagement(
                Fixtures.Action(json).AddChatItemAction?.Item,
                Fixtures.Now
            );
            Assert.IsNotNull(notice);
            Assert.AreEqual(type, notice.MessageType);
            Assert.AreEqual(link is null ? null : new Uri(link), notice.LearnMoreUrl);
            Assert.Contains(text, notice.Message.ToPlainText());
        }
    }

    // Recorded 2026-11-17.
    [TestMethod]
    [DataRow("TAB_SUBSCRIPTIONS", ChatMode.SubscribersOnly)]
    [DataRow("LIVE", ChatMode.LiveCommentary)]
    [DataRow("QUESTION_ANSWER", ChatMode.Open)]
    [DataRow("SOMETHING_NEW", ChatMode.Unknown)]
    public void ReadModeChange_ReadsTheModeFromTheIcon(string icon, ChatMode mode)
    {
        string action = Fixtures.Adds(
            "liveChatModeChangeMessageRenderer",
            $$$"""
            {"id":"x","timestampUsec":"1794911252203394","icon":{"iconType":"{{{icon}}}"},
            "text":{"runs":[{"text":"@TVN_Chile","bold":true},{"text":" turned on subscribers-only mode","bold":true}]},
            "subtext":{"runs":[{"text":"Only channel subscribers of "},{"text":"5 minutes"},
            {"text":" or longer can send messages"}]}}
            """
        );

        ChatModeChangeItem? change = NoticeReader.ReadModeChange(
            Fixtures.Action(action).AddChatItemAction?.Item,
            Fixtures.Now
        );

        Assert.IsNotNull(change);
        Assert.AreEqual(mode, change.Mode);
        Assert.AreEqual(icon, change.IconType);
        Assert.AreEqual("@TVN_Chile turned on subscribers-only mode", change.Text.ToPlainText());
        Assert.HasCount(3, change.Subtext);
    }

    [TestMethod]
    public void Read_OtherEntry_IsNoNotice()
    {
        Wire.ItemContainer? item = Fixtures.Action(Fixtures.Message("m1")).AddChatItemAction?.Item;

        Assert.IsNull(NoticeReader.ReadEngagement(item, Fixtures.Now));
        Assert.IsNull(NoticeReader.ReadModeChange(item, Fixtures.Now));
    }
}
