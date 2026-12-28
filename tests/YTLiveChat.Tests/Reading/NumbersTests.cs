using YTLiveChat.Reading;

namespace YTLiveChat.Tests.Reading;

[TestClass]
public sealed class NumbersTests
{
    // The ways languages group digits, and digits of other scripts.
    [TestMethod]
    [DataRow("1,000", 1000)]
    [DataRow("1.000", 1000)]
    [DataRow("1'000", 1000)]
    [DataRow("1 000", 1000)]
    [DataRow("1\u00a0000", 1000)]
    [DataRow("1\u202f000", 1000)]
    [DataRow("١٬٠٠٠", 1000)]
    [DataRow("۱۲", 12)]
    [DataRow("১২", 12)]
    [DataRow("१२", 12)]
    [DataRow("၁၂", 12)]
    [DataRow("\u202b12", 12)]
    [DataRow(" 12 ", 12)]
    [DataRow("12 months", null)]
    [DataRow("", null)]
    [DataRow("99999999999", null)]
    public void Whole_TextOfDigits_IsTheNumber(string text, int? expected) =>
        Assert.AreEqual(expected, Numbers.Whole(text));

    [TestMethod]
    [DataRow("Member for 1 month", 1)]
    [DataRow("Sent 5 2434 gift memberships", 5)]
    [DataRow("no number", null)]
    public void First_Sentence_IsItsFirstNumber(string text, int? expected) =>
        Assert.AreEqual(expected, Numbers.First(text));

    [TestMethod]
    [DataRow("25,066 watching", 25_066L)]
    [DataRow("1.16M subscribers", 1_160_000L)]
    [DataRow("584K views", 584_000L)]
    [DataRow("1.25 million subscribers", 1_250_000L)]
    [DataRow("130 thousand views", 130_000L)]
    [DataRow("1.9K votes", 1_900L)]
    [DataRow("1 vote", 1L)]
    [DataRow("5M", 5_000_000L)]
    [DataRow("1,24 Mio. Abonnenten", 124L)]
    [DataRow("No views", null)]
    [DataRow(null, null)]
    public void EnglishCount_Text_IsTheCountAtItsStart(string? text, long? expected) =>
        Assert.AreEqual(expected, Numbers.EnglishCount(text));
}
