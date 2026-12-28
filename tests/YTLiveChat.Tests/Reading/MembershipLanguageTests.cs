using System.Globalization;
using System.Text.Json;
using YTLiveChat.Tests.TestData;

namespace YTLiveChat.Tests.Reading;

/// <summary>
/// Membership entries in the words of YouTube's 38 interface languages, as of 2026-11-17. Each must give what English
/// gives, or nothing where a language writes the number as a word (Arabic "شهران" for two months); never another number.
/// </summary>
[TestClass]
public sealed class MembershipLanguageTests
{
    [TestMethod]
    public void Milestone_EveryLanguage_HasTheMonthsOfEnglish() =>
        LanguageSamples.Check(Load("milestone"), atLeast: 200, static (sample, _, item) =>
        {
            MembershipDetails details = Read("milestone", item);
            int? english = Read("milestone", sample.English).MilestoneMonths;
            int? expected = (details.HeaderPrimaryText ?? string.Empty).Any(char.IsDigit)
                ? english
                : null;
            return
                english is null
                || details.EventType != MembershipEventType.Milestone
                || details.MilestoneMonths != expected
                ? $"{details}"
                : null;
        });

    [TestMethod]
    public void GivenMemberships_EveryLanguage_HaveTheCountOfEnglish()
    {
        IReadOnlyList<LanguageSamples> samples = Load("purchase");
        LanguageSamples.Check(samples, atLeast: 100, static (sample, _, item) =>
            Read("purchase", item).GiftCount is var count
            && count != Read("purchase", sample.English).GiftCount
                ? count?.ToString(CultureInfo.InvariantCulture) ?? "none"
                : null
        );
        Assert.AreSequenceEqual(
            [1, 5, 20],
            samples
                .Select(static sample => Read("purchase", sample.English).GiftCount)
                .OfType<int>()
                .Distinct()
                .Order()
        );
    }

    [TestMethod]
    public void ReceivedMembership_EveryLanguage_HasTheGiverOfEnglish() =>
        LanguageSamples.Check(Load("redemption"), atLeast: 38, static (sample, _, item) =>
            Read("redemption", item).GifterUsername is var giver
            && (
                giver is not ['@', ..] || giver != Read("redemption", sample.English).GifterUsername
            )
                ? $"{giver}"
                : null
        );

    [TestMethod]
    [DataRow("newMember", MembershipEventType.New)]
    [DataRow("upgrade", MembershipEventType.Upgraded)]
    public void Joining_EnglishHasTypeAndLevel_OtherLanguagesTheLevel(
        string group,
        MembershipEventType type
    ) => LanguageSamples.Check(Load(group), atLeast: 38, (sample, language, item) =>
        {
            string? level = sample.English[1].GetString();
            MembershipDetails details = Read(group, item);
            bool isRight =
                language == "en"
                    ? details.EventType == type && details.LevelName == level
                    : details.EventType != MembershipEventType.Milestone;
            return isRight
                ? null
                : $"{details.EventType} {details.LevelName}, expected {type} {level}";
        });

    private static IReadOnlyList<LanguageSamples> Load(string group) =>
        LanguageSamples.Load("membership-languages.json", group);

    private static MembershipDetails Read(string group, JsonElement words)
    {
        const string Author =
            """ "id":"x","authorName":{"simpleText":"@viewer"},"authorExternalChannelId":"UCviewer" """;
        string text = LanguageSamples.Text(words);
        (string renderer, string field) = group switch
        {
            "milestone" => ("liveChatMembershipItemRenderer", $"\"headerPrimaryText\":{text}"),
            "purchase" => (
                "liveChatSponsorshipsGiftPurchaseAnnouncementRenderer",
                $$$"""
                "header":{"liveChatSponsorshipsHeaderRenderer":{"primaryText":{{{text}}}} }
                """
            ),
            "redemption" => (
                "liveChatSponsorshipsGiftRedemptionAnnouncementRenderer",
                $"\"message\":{text}"
            ),
            _ => ("liveChatMembershipItemRenderer", $"\"headerSubtext\":{text}"),
        };
        return Fixtures.ChatItem(renderer, $"{{{Author},{field}}}").MembershipDetails
            ?? throw new AssertFailedException("The sample is no membership.");
    }
}
