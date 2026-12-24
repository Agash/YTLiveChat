using System.Text.Json;
using YTLiveChat.Contracts.Models;
using YTLiveChat.Contracts.Services;
using YTLiveChat.Helpers;
using YTLiveChat.Tests.TestData;
using Action = YTLiveChat.Models.Response.Action;

namespace YTLiveChat.Tests.Helpers;

[TestClass]
public class GiftComboTrackerTests
{
    private static (List<GiftItem> Gifts, List<GiftComboUpdatedEventArgs> Combos) Run(
        GiftComboTracker tracker,
        IEnumerable<string> actions
    )
    {
        List<GiftItem> gifts = [];
        List<GiftComboUpdatedEventArgs> combos = [];
        foreach (string json in actions)
        {
            Action action = JsonSerializer.Deserialize<Action>(json)!;
            if (action.ToPinnedGift() is { } pin)
            {
                tracker.Pinned(pin);
            }

            if (action.ToGiftOverlayId() is { } overlay)
            {
                tracker.ShownOverChat(overlay);
            }

            if (action.ToGiftPopup() is { } popup && tracker.Popup(popup) is { } combo)
            {
                combos.Add(combo);
            }

            if (action.ToGiftItem() is { } gift)
            {
                tracker.Complete(gift);
                gifts.Add(gift);
            }
        }

        return (gifts, combos);
    }

    [TestMethod]
    public void Popup_ComboOfFive_ReportsOneGiftThenEachNewTotal()
    {
        (List<GiftItem> gifts, List<GiftComboUpdatedEventArgs> combos) = Run(
            new GiftComboTracker(),
            GiftWidgetTestData.SnowflakeHeartCombo()
        );

        GiftItem gift = gifts.Single();
        Assert.AreEqual("snowflake_heart", gift.GiftKey);
        Assert.AreEqual("UCcombosender0000000000", gift.AuthorChannelId);
        Assert.IsNull(gift.ComboCount);
        Assert.IsNull(gift.TickerDuration);
        Assert.IsFalse(gift.ShowsOverChat);
        CollectionAssert.AreEqual(new[] { 2, 3, 4, 5 }, combos.Select(c => c.ComboCount).ToArray());
        Assert.IsTrue(combos.All(c => c.GiftId == gift.Id && c.GiftKey == "snowflake_heart"));
        Assert.IsTrue(combos.All(c => c.AuthorHandle == "@ComboSender"));
    }

    [TestMethod]
    public void Popup_RepeatedCount_ReportsNothing()
    {
        string[] combo = GiftWidgetTestData.SnowflakeHeartCombo();
        (_, List<GiftComboUpdatedEventArgs> combos) = Run(
            new GiftComboTracker(),
            [.. combo, combo[^1], combo[2]]
        );

        Assert.HasCount(4, combos);
    }

    [TestMethod]
    public void Popup_AfterTheMessage_LinksToTheGift()
    {
        string[] combo = GiftWidgetTestData.SnowflakeHeartCombo();
        (List<GiftItem> gifts, List<GiftComboUpdatedEventArgs> combos) = Run(
            new GiftComboTracker(),
            [combo[1], combo[0], combo[2]]
        );

        Assert.AreEqual(gifts.Single().Id, combos.Single().GiftId);
        Assert.AreEqual(2, combos.Single().ComboCount);
    }

    [TestMethod]
    public void Complete_PinnedGiftWithAnimation_CarriesPinAndOverlayAndChannel()
    {
        (List<GiftItem> gifts, List<GiftComboUpdatedEventArgs> combos) = Run(
            new GiftComboTracker(),
            GiftWidgetTestData.OhDeerPinnedWithAnimation()
        );

        GiftItem gift = gifts.Single();
        Assert.AreEqual("oh_deer", gift.GiftKey);
        Assert.AreEqual(TimeSpan.FromSeconds(120), gift.TickerDuration);
        CollectionAssert.AreEqual(
            new[] { "A900FF", "8689FC", "A4A6FF" },
            gift.BackgroundColors.ToArray()
        );
        Assert.IsTrue(gift.ShowsOverChat);
        Assert.AreEqual("UCdeersender00000000000", gift.AuthorChannelId);
        Assert.IsEmpty(combos);
    }

    [TestMethod]
    public void Complete_PinnedGiftWithoutPopup_TakesTheChannelFromThePin()
    {
        GiftComboTracker tracker = new();
        tracker.Pinned(new PinnedGift("gift", TimeSpan.FromSeconds(60), "UCsender", ["A900FF"]));
        GiftItem gift = new()
        {
            Id = "gift",
            AuthorHandle = "@sender",
            Text = "sent Sunshine",
        };

        tracker.Complete(gift);

        Assert.AreEqual("UCsender", gift.AuthorChannelId);
        Assert.AreEqual("A900FF", gift.BackgroundColors.Single());
    }

    [TestMethod]
    public void ToPinnedGift_SuperStickerTicker_ReturnsNull()
    {
        Action action = JsonSerializer.Deserialize<Action>(
            """
            {"addLiveChatTickerItemAction":{"item":{"liveChatTickerSponsorItemRenderer":{"id":"x","durationSec":60,
            "fullDurationSec":60,"showItemEndpoint":{"showLiveChatItemEndpoint":{"renderer":{"liveChatPaidStickerRenderer":
            {"id":"x","purchaseAmountText":{"simpleText":"$5.00"}}}}}}}}}
            """
        )!;

        Assert.IsNull(action.ToPinnedGift());
    }
}
