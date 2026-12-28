using YTLiveChat.Tests.TestData;

namespace YTLiveChat.Tests.Reading;

[TestClass]
public sealed class MembershipReaderTests
{
    private const string Member = "liveChatMembershipItemRenderer";
    private const string Purchase = "liveChatSponsorshipsGiftPurchaseAnnouncementRenderer";
    private const string Redemption = "liveChatSponsorshipsGiftRedemptionAnnouncementRenderer";

    [TestMethod]
    public void Read_NewMember_HasTheLevelAndTheWelcome()
    {
        ChatItem item = Fixtures.ChatItem(Member, MembershipSamples.New);

        MembershipDetails? details = item.MembershipDetails;
        Assert.IsNotNull(details);
        Assert.AreEqual(MembershipEventType.New, details.EventType);
        Assert.AreEqual("The Level", details.LevelName);
        Assert.AreEqual("Member (6 months)", details.MembershipBadgeLabel);
        Assert.AreEqual("Welcome to The Level!", details.HeaderSubtext);
        Assert.IsTrue(item.Author.IsMember);
        Assert.AreEqual("Welcome to The Level!", item.Message.ToPlainText());
    }

    [TestMethod]
    public void Read_NewMemberInOneText_KeepsTheLevelsOwnMark()
    {
        ChatItem item = Fixtures.ChatItem(Member, MembershipSamples.NewWithExclamationMark);

        MembershipDetails? details = item.MembershipDetails;
        Assert.IsNotNull(details);
        Assert.AreEqual(MembershipEventType.New, details.EventType);
        Assert.AreEqual("The Level!", details.LevelName);
    }

    [TestMethod]
    public void Read_NewMemberWithNewBadge_TakesTheLevelFromTheWelcome()
    {
        ChatItem item = Fixtures.ChatItem(Member, MembershipSamples.NewWithBadge);

        MembershipDetails? details = item.MembershipDetails;
        Badge? badge = item.Author.Badge;
        Assert.IsNotNull(badge);
        Assert.IsNotNull(details);
        Assert.AreEqual(MembershipEventType.New, details.EventType);
        Assert.AreEqual("the Level", details.LevelName);
        Assert.AreEqual("New member", badge.Label);
    }

    [TestMethod]
    public void Read_WelcomeInAnotherLanguage_HasTheLevelInItsMiddle()
    {
        ChatItem item = Fixtures.ChatItem(Member, MembershipSamples.NewInAnotherLanguage);

        MembershipDetails? details = item.MembershipDetails;
        Assert.IsNotNull(details);
        Assert.AreEqual(MembershipEventType.New, details.EventType);
        Assert.AreEqual("レベル", details.LevelName);
    }

    [TestMethod]
    public void Read_RejoinedMember_IsNewWithTheTimeOfTheBadge()
    {
        ChatItem item = Fixtures.ChatItem(Member, MembershipSamples.NewWithOldBadge);

        MembershipDetails? details = item.MembershipDetails;
        Assert.IsNotNull(details);
        Assert.AreEqual(MembershipEventType.New, details.EventType);
        Assert.AreEqual("A Level", details.LevelName);
        Assert.AreEqual("Member (1 year)", details.MembershipBadgeLabel);
    }

    [TestMethod]
    public void Read_Upgrade_HasTheNewLevel()
    {
        // Recorded 2026-04-15, https://github.com/Agash/YTLiveChat/issues/42.
        ChatItem item = Fixtures.ChatItem(Member, MembershipSamples.Upgraded);

        MembershipDetails? details = item.MembershipDetails;
        Assert.IsNotNull(details);
        Assert.AreEqual(MembershipEventType.Upgraded, details.EventType);
        Assert.AreEqual("Second Level", details.LevelName);
        Assert.AreEqual("Upgraded membership to Second Level!", details.HeaderSubtext);
        Assert.IsTrue(item.Author.IsMember);
    }

    [TestMethod]
    public void Read_Milestone_HasMonthsLevelAndTheMembersMessage()
    {
        ChatItem item = Fixtures.ChatItem(Member, MembershipSamples.Milestone);

        MembershipDetails? details = item.MembershipDetails;
        Badge? badge = item.Author.Badge;
        Assert.IsNotNull(badge);
        Assert.IsNotNull(details);
        Assert.AreEqual(MembershipEventType.Milestone, details.EventType);
        Assert.AreEqual(27, details.MilestoneMonths);
        Assert.AreEqual("The Level", details.LevelName);
        Assert.AreEqual("Member for 27 months", details.HeaderPrimaryText);
        Assert.IsNotNull(badge.Thumbnail);
        Assert.AreEqual(new Uri("https://yt3.ggpht.com/image14"), badge.Thumbnail.Url);
        Assert.AreEqual("Hope all is well", item.Message.ToPlainText());
    }

    [TestMethod]
    public void Read_MilestoneWithoutAMessage_HasNone()
    {
        ChatItem item = Fixtures.ChatItem(
            Member,
            """
            {"id":"x","headerPrimaryText":{"runs":[{"text":"Member for "},{"text":"3"},{"text":" months"}]},
            "headerSubtext":{"simpleText":"The Level"}}
            """
        );

        MembershipDetails? details = item.MembershipDetails;
        Assert.IsNotNull(details);
        Assert.AreEqual(3, details.MilestoneMonths);
        Assert.IsEmpty(item.Message);
    }

    [TestMethod]
    public void Read_TickerMilestone_IsReadLikeTheMessage()
    {
        ChatItem? item = Fixtures.ChatItem(SuperChatSamples.MemberTicker);
        Assert.IsNotNull(item);

        MembershipDetails? details = item.MembershipDetails;
        Assert.IsNotNull(details);
        Assert.IsTrue(item.IsTicker);
        Assert.AreEqual(MembershipEventType.Milestone, details.EventType);
        Assert.AreEqual(7, details.MilestoneMonths);
        Assert.AreEqual("@viewer18", item.Author.Name);
    }

    [TestMethod]
    public void Read_GivenMemberships_HasGiverAndCount()
    {
        (string Json, string Giver, int Count, bool IsModerator, string? Label)[] cases =
        [
            (MembershipSamples.GivesOne, "AGiver", 1, false, null),
            (MembershipSamples.GivesFive, "AnotherGiver", 5, false, null),
            (MembershipSamples.GivesTwenty, "AModGiver", 20, true, "Member (2 months)"),
            (MembershipSamples.GivesFifty, "AnotherModGiver", 50, true, "Member (6 months)"),
        ];
        foreach ((string json, string giver, int count, bool isModerator, string? label) in cases)
        {
            ChatItem item = Fixtures.ChatItem(Purchase, json);

            MembershipDetails? details = item.MembershipDetails;
            Assert.IsNotNull(details);
            Assert.AreEqual(MembershipEventType.GiftPurchase, details.EventType);
            Assert.AreEqual(giver, item.Author.Name);
            Assert.AreEqual(giver, details.GifterUsername);
            Assert.AreEqual(count, details.GiftCount);
            Assert.AreEqual(isModerator, item.Author.IsModerator);
            Assert.AreEqual(label, item.Author.Badge is { } badge ? badge.Label : null);
            // Anyone can give memberships; only the badge makes the giver a member.
            Assert.AreEqual(label is not null, item.Author.IsMember);
        }
    }

    [TestMethod]
    public void Read_TickerGivenMemberships_HasGiverAndCount()
    {
        ChatItem? item = Fixtures.ChatItem(SuperChatSamples.GivenMembershipsTicker);
        Assert.IsNotNull(item);

        MembershipDetails? details = item.MembershipDetails;
        Assert.IsNotNull(details);
        Assert.IsTrue(item.IsTicker);
        Assert.AreEqual(10, details.GiftCount);
        Assert.AreEqual("@viewer14", details.GifterUsername);
    }

    [TestMethod]
    public void Read_ReceivedMembership_HasGiverAndRecipient()
    {
        ChatItem item = Fixtures.ChatItem(Redemption, MembershipSamples.Receives);

        MembershipDetails? details = item.MembershipDetails;
        Assert.IsNotNull(details);
        Assert.AreEqual(MembershipEventType.GiftRedemption, details.EventType);
        Assert.AreEqual("A Giver", details.GifterUsername);
        Assert.AreEqual("ARecipient", details.RecipientUsername);
        Assert.IsNull(details.LevelName);
        Assert.IsTrue(item.Author.IsMember);
    }

    [TestMethod]
    public void Read_TwoNumbersInTheHeadline_TakesTheFirstOfTheSentence()
    {
        // A channel named with digits only gives a second number.
        ChatItem item = Fixtures.ChatItem(
            Purchase,
            """
            {"id":"x","header":{"liveChatSponsorshipsHeaderRenderer":{"authorName":{"simpleText":"@a"},"primaryText":
            {"runs":[{"text":"Sent "},{"text":"5"},{"text":" "},{"text":"2434"},{"text":" gift memberships"}]}}}}
            """
        );

        MembershipDetails? details = item.MembershipDetails;
        Assert.IsNotNull(details);
        Assert.AreEqual(5, details.GiftCount);
    }
}
