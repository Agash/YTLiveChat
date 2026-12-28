using YTLiveChat.Events;
using YTLiveChat.Reading;
using YTLiveChat.Tests.TestData;
using YTLiveChat.Wire;

namespace YTLiveChat.Tests.Reading;

[TestClass]
public sealed class GiftComboTrackerTests
{
    [TestMethod]
    public void Popup_ComboOfFive_ReportsOneGiftThenEachNewTotal()
    {
        (List<GiftItem> gifts, List<GiftComboUpdatedEventArgs> combos) = Run(GiftSamples.Combo());

        GiftItem gift = gifts.Single();
        Assert.AreEqual("snowflake_heart", gift.GiftKey);
        Assert.AreEqual("UCcombosender0000000000", gift.AuthorChannelId);
        Assert.IsNull(gift.ComboCount);
        Assert.IsNull(gift.TickerDuration);
        Assert.IsFalse(gift.ShowsOverChat);
        Assert.AreSequenceEqual([2, 3, 4, 5], combos.Select(static c => c.ComboCount));
        Assert.IsTrue(
            combos.TrueForAll(c => c.GiftId == gift.Id && c.GiftKey == "snowflake_heart")
        );
        Assert.IsTrue(combos.TrueForAll(static c => c.AuthorHandle == "@viewer6"));
    }

    [TestMethod]
    public void Popup_CountThatDoesNotGrow_ReportsNothing()
    {
        string[] combo = GiftSamples.Combo();

        Assert.HasCount(4, Run([.. combo, combo[^1], combo[2]]).Combos);
    }

    [TestMethod]
    public void Popup_AfterTheMessage_BelongsToTheGift()
    {
        string[] combo = GiftSamples.Combo();

        (List<GiftItem> gifts, List<GiftComboUpdatedEventArgs> combos) = Run([
            combo[1],
            combo[0],
            combo[2],
        ]);

        Assert.AreEqual(gifts.Single().Id, combos.Single().GiftId);
        Assert.AreEqual(2, combos.Single().ComboCount);
    }

    [TestMethod]
    public void Complete_PinnedGiftWithAnimation_CarriesBothAndTheChannel()
    {
        (List<GiftItem> gifts, List<GiftComboUpdatedEventArgs> combos) = Run(
            GiftSamples.PinnedWithAnimation()
        );

        GiftItem gift = gifts.Single();
        Assert.AreEqual("oh_deer", gift.GiftKey);
        Assert.AreEqual(TimeSpan.FromSeconds(120), gift.TickerDuration);
        Assert.AreSequenceEqual(["A900FF", "8689FC", "A4A6FF"], gift.BackgroundColors);
        Assert.IsTrue(gift.ShowsOverChat);
        Assert.AreEqual("UCdeersender00000000000", gift.AuthorChannelId);
        Assert.IsEmpty(combos);
    }

    [TestMethod]
    public void Complete_PinnedGiftWithoutPopup_TakesTheChannelFromThePin()
    {
        GiftComboTracker tracker = new();
        tracker.Pinned(new PinnedGift("gift", TimeSpan.FromSeconds(60), "UCsender", ["A900FF"]));

        GiftItem gift = tracker.Complete(
            new GiftItem
            {
                Id = "gift",
                AuthorHandle = "@sender",
                Text = "sent Sunshine",
            }
        );

        Assert.AreEqual("UCsender", gift.AuthorChannelId);
        Assert.AreEqual("A900FF", gift.BackgroundColors.Single());
    }

    private static (List<GiftItem> Gifts, List<GiftComboUpdatedEventArgs> Combos) Run(
        string[] actions
    )
    {
        GiftComboTracker tracker = new();
        List<GiftItem> gifts = [];
        List<GiftComboUpdatedEventArgs> combos = [];
        foreach (ChatAction action in actions.Select(Fixtures.Action))
        {
            if (GiftReader.PinOf(action) is { } pin)
            {
                tracker.Pinned(pin);
            }

            foreach (WidgetContent widget in GiftReader.Widgets(action))
            {
                if (widget.GiftOverlayItemViewModel?.Id is { } overlay)
                {
                    tracker.ShownOverChat(overlay);
                }

                if (GiftReader.PopupOf(widget) is { } popup && tracker.Popup(popup) is { } combo)
                {
                    combos.Add(combo);
                }
            }

            if (GiftReader.Read(action.AddChatItemAction?.Item) is { } gift)
            {
                gifts.Add(tracker.Complete(gift));
            }
        }

        return (gifts, combos);
    }
}
