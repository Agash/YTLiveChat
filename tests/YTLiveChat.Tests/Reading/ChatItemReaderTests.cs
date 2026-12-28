using YTLiveChat.Reading;
using YTLiveChat.Tests.TestData;

namespace YTLiveChat.Tests.Reading;

[TestClass]
public sealed class ChatItemReaderTests
{
    private const string Text = "liveChatTextMessageRenderer";
    private const string Paid = "liveChatPaidMessageRenderer";

    [TestMethod]
    public void Read_TextMessage_HasAuthorTextAndTime()
    {
        ChatItem? item = Fixtures.ChatItem(Fixtures.Message("m1"));
        Assert.IsNotNull(item);

        Assert.AreEqual("m1", item.Id);
        Assert.AreEqual("@author", item.Author.Name);
        Assert.AreEqual("@author", item.Author.Handle);
        Assert.AreEqual("UCauthor", item.Author.ChannelId);
        Assert.AreEqual("hello", item.Message.ToPlainText());
        Assert.AreEqual(DateTimeOffset.UnixEpoch.AddTicks(17760336417186430), item.Timestamp);
        Assert.IsNull(item.Author.Badge);
        Assert.IsNull(item.Superchat);
        Assert.IsNull(item.MembershipDetails);
        Assert.IsFalse(
            item.Author.IsOwner
                || item.Author.IsModerator
                || item.Author.IsVerified
                || item.Author.IsMember
        );
        Assert.IsFalse(item.IsTicker);
    }

    [TestMethod]
    public void Read_StandardEmoji_IsTheCharacterWithItsImage()
    {
        ChatItem item = Fixtures.ChatItem(Text, MessageSamples.WithStandardEmoji);

        Assert.HasCount(2, item.Message);
        Assert.AreEqual("Congratulations ", ((TextPart)item.Message[0]).Text);
        EmojiPart emoji = Assert.IsInstanceOfType<EmojiPart>(item.Message[1]);
        Assert.AreEqual("🥳", emoji.EmojiText);
        Assert.AreEqual(":partying_face:", emoji.Alt);
        Assert.AreEqual(
            new Uri("https://fonts.gstatic.com/s/e/notoemoji/15.1/1f973/72.png"),
            emoji.Url
        );
        Assert.IsFalse(emoji.IsCustomEmoji);
        Assert.AreEqual("Congratulations 🥳", item.Message.ToPlainText());
    }

    [TestMethod]
    public void Read_CustomEmoji_IsItsShortcutWithItsImage()
    {
        ChatItem item = Fixtures.ChatItem(Text, MessageSamples.WithChannelEmoji);

        EmojiPart emoji = Assert.IsInstanceOfType<EmojiPart>(item.Message[1]);
        Assert.IsTrue(emoji.IsCustomEmoji);
        Assert.AreEqual(":customcat:", emoji.EmojiText);
        Assert.AreEqual(new Uri("https://yt3.ggpht.com/image61"), emoji.Url);
    }

    [TestMethod]
    public void Read_TextAroundEmoji_KeepsTheOrder()
    {
        ChatItem item = Fixtures.ChatItem(Text, MessageSamples.Mixed);

        Assert.AreEqual("Text part 1, 👍 then more text.", item.Message.ToPlainText());
        Assert.HasCount(3, item.Message);
    }

    [TestMethod]
    public void Read_LeaderboardRank_ComesFromTheButtonBeforeTheMessage()
    {
        ChatItem? item = Fixtures.ChatItem(MessageSamples.WithRank);
        Assert.IsNotNull(item);

        Assert.AreEqual("a message", item.Message.ToPlainText());
        Assert.AreEqual(3, item.ViewerLeaderboardRank);
        Assert.IsTrue(item.Author.IsMember);
    }

    [TestMethod]
    public void Read_SuperChat_HasAmountCurrencyAndMessage()
    {
        ChatItem item = Fixtures.ChatItem(Paid, SuperChatSamples.Message);

        Assert.AreEqual("SC_ID_PAID_MSG_01", item.Id);
        Assert.IsNotNull(item.Superchat);
        Assert.AreEqual("$10.00", item.Superchat.AmountString);
        Assert.AreEqual(10m, item.Superchat.AmountValue);
        Assert.AreEqual("USD", item.Superchat.Currency);
        Assert.AreEqual("Great stream! Keep it up!", item.Message.ToPlainText());
        Assert.IsNull(item.Superchat.Sticker);
    }

    [TestMethod]
    public void Read_SuperSticker_HasTheLargestImage()
    {
        ChatItem? item = Fixtures.ChatItem(SuperChatSamples.StickerWithNote);
        Assert.IsNotNull(item);

        Assert.IsNotNull(item?.Superchat?.Sticker);
        Assert.AreEqual("@viewer20", item.Author.Name);
        Assert.AreEqual("NT$14.00", item.Superchat.AmountString);
        Assert.AreEqual("TWD", item.Superchat.Currency);
        Assert.AreEqual(new Uri("https://yt3.ggpht.com/image57"), item.Superchat.Sticker.Url);
        Assert.AreEqual("Beaming face with smiling eyes", item.Superchat.Sticker.Alt);
        Assert.IsEmpty(item.Message);
    }

    [TestMethod]
    public void Read_SuperStickerOfAMember_HasTheBadge()
    {
        ChatItem? item = Fixtures.ChatItem(SuperChatSamples.Sticker);
        Assert.IsNotNull(item);

        Superchat? superchat = item.Superchat;
        Badge? badge = item.Author.Badge;
        Assert.IsNotNull(badge);
        Assert.IsNotNull(superchat);
        Assert.AreEqual("¥1,600", superchat.AmountString);
        Assert.AreEqual(1600m, superchat.AmountValue);
        Assert.IsTrue(item.Author.IsMember);
        Assert.AreEqual("Member (3 years)", badge.Label);
    }

    [TestMethod]
    public void Read_TickerSuperChat_IsMarkedAndNamesTheHandle()
    {
        ChatItem? item = Fixtures.ChatItem(SuperChatSamples.TickerWithHandle);
        Assert.IsNotNull(item);

        Superchat? superchat = item.Superchat;
        Badge? badge = item.Author.Badge;
        Assert.IsNotNull(badge);
        Assert.IsNotNull(superchat);
        Assert.IsTrue(item.IsTicker);
        Assert.AreEqual("token-32", item.Id);
        Assert.AreEqual("@viewer17", item.Author.Handle);
        Assert.AreEqual("UCchannel000000000000010", item.Author.ChannelId);
        Assert.AreEqual(5630m, superchat.AmountValue);
        Assert.AreEqual("JPY", superchat.Currency);
        Assert.AreEqual("Member (1 year)", badge.Label);
    }

    [TestMethod]
    public void Read_TickerSuperChatWithoutUsername_ReadsTheEntryInside()
    {
        ChatItem? item = Fixtures.ChatItem(SuperChatSamples.Ticker);
        Assert.IsNotNull(item);

        Superchat? superchat = item.Superchat;
        Assert.IsNotNull(superchat);
        Assert.IsTrue(item.IsTicker);
        Assert.AreEqual("@viewer16", item.Author.Name);
        Assert.AreEqual("¥500", superchat.AmountString);
        Assert.HasCount(3, item.Message);
    }

    [TestMethod]
    public void Read_ActionsOfOtherKinds_AreNoChatItems()
    {
        string[] others =
        [
            BannerSamples.Pinned,
            MessageSamples.Removed,
            NoticeSamples.SubscribersOnly,
            NoticeSamples.ModeChange,
            MessageSamples.Placeholder,
            MessageSamples.ModerationState,
            GiftSamples.WithJewels,
            PollSamples.OpenedWithImages,
            PollSamples.Updated,
            .. GiftSamples.PinnedWithAnimation(),
        ];
        foreach (string action in others)
        {
            Assert.IsNull(Fixtures.ChatItem(action), action);
        }
    }

    [TestMethod]
    public void Read_NoTimestamp_TakesTheGivenTime()
    {
        ChatItem item = Fixtures.ChatItem(Text, """{"id":"x","authorName":{"simpleText":"@a"}}""");

        Assert.AreEqual(Fixtures.Now, item.Timestamp);
        Assert.IsEmpty(item.Message);
    }

    [TestMethod]
    public void Read_SuperChatAndReplies_ShareTheKey()
    {
        // A Super Chat and the reply count for it, recorded 2026-11-17 with the author and message replaced.
        Wire.ChatResponse response = Fixtures.Response(Fixtures.Text("superchat-replies.json"));
        ChatItem item = (response.ContinuationContents?.LiveChatContinuation?.Actions ?? [])
            .Select(static raw => Fixtures.ChatItem(raw.GetRawText()))
            .OfType<ChatItem>()
            .Single();

        ReplyCountItem? replies = EntityReader.ToReplyCount(EntityReader.Read(response).Single());

        Superchat? superchat = item.Superchat;
        Assert.IsNotNull(superchat);
        Assert.IsNotNull(replies);
        Assert.AreEqual(replies.EntityKey, superchat.ReplyCountEntityKey);
        Assert.AreEqual(0L, replies.Count);
    }
}
