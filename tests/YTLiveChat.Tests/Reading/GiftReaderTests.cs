using System.Text.Json;
using YTLiveChat.Reading;
using YTLiveChat.Tests.TestData;

namespace YTLiveChat.Tests.Reading;

[TestClass]
public sealed class GiftReaderTests
{
    [TestMethod]
    public void Read_GiftWithPrice_HasNamePriceAndIcon()
    {
        GiftItem? gift = Read(GiftSamples.WithJewels);

        Assert.IsNotNull(gift);
        Assert.AreEqual("token-18", gift.Id);
        Assert.AreEqual("@viewer5", gift.AuthorHandle);
        Assert.AreEqual("Gold coin", gift.GiftItemName);
        Assert.AreEqual(10, gift.JewelAmount);
        Assert.AreEqual("GIFT", gift.GiftImageName);
        Assert.AreEqual("FF0000", gift.GiftImageColor);
        Assert.IsNull(gift.GiftImage);
    }

    [TestMethod]
    public void Read_GiftWithImages_HasTheLargestAndTheKey()
    {
        GiftItem? gift = Read(GiftSamples.WithImages);

        Assert.IsNotNull(gift);
        Assert.AreEqual("Sparkles", gift.GiftItemName);
        Assert.IsNull(gift.JewelAmount, "A single gift's text does not name its price.");
        Assert.IsNull(gift.ComboCount);
        Assert.AreEqual("sparkles", gift.GiftKey);
        Assert.IsNotNull(gift.GiftImage);
        Assert.AreEqual(
            new Uri(
                "https://www.gstatic.com/youtube/img/pdg/gift/assets/sparkles_v2_320x320.png=w640-h640"
            ),
            gift.GiftImage.Url
        );
        Assert.IsNotNull(gift.AuthorAvatar);
    }

    [TestMethod]
    public void Read_OtherEntry_IsNoGift() => Assert.IsNull(Read(Fixtures.Message("m1")));

    // The words of gifts in YouTube's 38 interface languages, as of 2026-11-17. The key comes from the
    // image's file and is the same in all of them.
    [TestMethod]
    public void Read_SingleGift_EveryLanguage_HasTheKeyOfEnglish()
    {
        IReadOnlyList<LanguageSamples> samples = LanguageSamples.Load(
            "gift-languages.json",
            "single"
        );
        LanguageSamples.Check(samples, atLeast: 100, static (sample, language, item) =>
        {
            GiftItem gift = Read(item);
            bool isRight =
                gift.GiftKey is not null
                && gift.GiftKey == Read(sample.English).GiftKey
                && gift.ComboCount is null
                && gift.JewelAmount is null
                && (language != "en" || gift.GiftItemName == NameInLabel(item));
            return isRight ? null : gift.ToString();
        });
        Assert.HasCount(
            samples.Count,
            samples.Select(static s => Read(s.English).GiftKey).Distinct()
        );
    }

    [TestMethod]
    public void Read_Combo_EveryLanguage_NeverDiffersFromEnglish() =>
        LanguageSamples.Check(
            LanguageSamples.Load("gift-languages.json", "combo"),
            atLeast: 100,
            static (sample, _, item) =>
            {
                GiftItem gift = Read(item);
                GiftItem english = Read(sample.English);
                bool isRight =
                    english is { ComboCount: > 1, JewelAmount: > 0 }
                    && english.GiftItemName == NameInLabel(sample.English)
                    && gift.GiftKey == english.GiftKey
                    && (gift.ComboCount ?? english.ComboCount) == english.ComboCount
                    && (gift.JewelAmount ?? english.JewelAmount) == english.JewelAmount;
                return isRight ? null : gift.ToString();
            }
        );

    [TestMethod]
    [DataRow(
        "https://www.gstatic.com/youtube/img/pdg/gift/assets/sparkles_v2_320x320.png=w480-h480",
        "sparkles"
    )]
    [DataRow("//www.gstatic.com/youtube/img/pdg/gift/assets/gold_coin.png=w480-h480", "gold_coin")]
    [DataRow("//www.gstatic.com/youtube/img/pdg/gift/assets/ramen_jp.png=w480-h480", "ramen_jp")]
    [DataRow(
        "//www.gstatic.com/youtube/img/pdg/gift/assets/laughing_bear_www.png",
        "laughing_bear_www"
    )]
    [DataRow("//www.gstatic.com/youtube/img/other/heart.png", null)]
    public void Read_Key_ComesFromTheFileName(string address, string? expected)
    {
        GiftItem? gift = Read(
            Fixtures.Adds(
                "giftMessageViewModel",
                $$$$"""
                {"id":"x","text":{"content":"sent Heart"},"authorName":{"content":"@a"},
                "giftImage":{"sources":[{"url":"{{{{address}}}}"}]}}
                """
            )
        );

        Assert.IsNotNull(gift);
        Assert.AreEqual(expected, gift.GiftKey);
        Assert.AreEqual("Heart", gift.GiftItemName);
    }

    [TestMethod]
    public void PinOf_SuperSticker_IsNoGift() =>
        Assert.IsNull(
            GiftReader.PinOf(
                Fixtures.Action(
                    """
                    {"addLiveChatTickerItemAction":{"item":{"liveChatTickerSponsorItemRenderer":{"id":"x",
                    "durationSec":60,"fullDurationSec":60,"showItemEndpoint":{"showLiveChatItemEndpoint":{"renderer":
                    {"liveChatPaidStickerRenderer":{"id":"x","purchaseAmountText":{"simpleText":"$5.00"}}}}}}}}}
                    """
                )
            )
        );

    private static GiftItem? Read(string action) =>
        GiftReader.Read(Fixtures.Action(action).AddChatItemAction?.Item);

    private static GiftItem Read(JsonElement words) =>
        Read(
            Fixtures.Adds(
                "giftMessageViewModel",
                $$$"""
                {"id":"x","authorName":{"content":"@viewer"},"text":{"content":{{{words.GetProperty(
                    "text"
                ).GetRawText()}}}},
                "giftImage":{"sources":[{"url":{{{words.GetProperty("image").GetRawText()}}}}]},
                "giftImageA11yLabel":{{{words.GetProperty("label").GetRawText()}}} }
                """
            )
        ) ?? throw new AssertFailedException("The sample is no gift.");

    private static string NameInLabel(JsonElement words)
    {
        string label = words.GetProperty("label").GetString() ?? string.Empty;
        return label[(label.LastIndexOf(", ", StringComparison.Ordinal) + 2)..];
    }
}
