using YTLiveChat.Events;

namespace YTLiveChat.Reading;

/// <summary>
/// Joins a gift's chat message with its widgets. The popup has an id of its own, so sender and gift key link it to the
/// message; it usually comes before the message in the same answer, sometimes after. The pin and the animation carry the
/// message's id and come before it.
/// </summary>
internal sealed class GiftComboTracker
{
    // Bounds the state of a long stream; a combo lasts seconds, so dropping old entries loses nothing in practice.
    private const int MaxEntries = 1024;

    private readonly Dictionary<string, Combo> _popups = [with(StringComparer.Ordinal)];
    private readonly Dictionary<(string Handle, string? Key), Combo> _unlinkedPopups = [];
    private readonly Dictionary<(string Handle, string? Key), string> _giftsWithoutPopup = [];
    private readonly Dictionary<string, PinnedGift> _pins = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, bool> _overlays = [with(StringComparer.Ordinal)];

    /// <summary>Remembers a pin for the message that follows.</summary>
    public void Pinned(PinnedGift pin) => Set(_pins, pin.Id, pin);

    /// <summary>Remembers an animation for the message that follows.</summary>
    public void ShownOverChat(string giftId) => Set(_overlays, giftId, value: true);

    /// <summary>Records a popup; returns the combo's new total when it grew for a gift already reported.</summary>
    public GiftComboUpdatedEventArgs? Popup(GiftPopup popup)
    {
        if (_popups.TryGetValue(popup.Id, out Combo? known))
        {
            if (popup.ComboCount <= known.Popup.ComboCount)
            {
                return null;
            }

            known.Popup = popup;
            return known.ToEventArgs();
        }

        Combo combo = new(popup);
        Set(_popups, popup.Id, combo);
        (string, string?) sender = (popup.AuthorHandle, popup.GiftKey);
        if (_giftsWithoutPopup.TryGetValue(sender, out string? giftId))
        {
            _ = _giftsWithoutPopup.Remove(sender);
            combo.GiftId = giftId;
            return popup.ComboCount > 1 ? combo.ToEventArgs() : null;
        }

        Set(_unlinkedPopups, sender, combo);
        return null;
    }

    /// <summary>The gift with what its widgets told before its message came.</summary>
    public GiftItem Complete(GiftItem gift)
    {
        if (_pins.TryGetValue(gift.Id, out PinnedGift? pin))
        {
            _ = _pins.Remove(gift.Id);
            gift = gift with
            {
                TickerDuration = pin.Duration,
                AuthorChannelId = pin.AuthorChannelId,
                BackgroundColors = pin.BackgroundColors,
            };
        }

        if (_overlays.Remove(gift.Id))
        {
            gift = gift with { ShowsOverChat = true };
        }

        (string, string?) sender = (gift.AuthorHandle, gift.GiftKey);
        if (!_unlinkedPopups.TryGetValue(sender, out Combo? combo))
        {
            Set(_giftsWithoutPopup, sender, gift.Id);
            return gift;
        }

        _ = _unlinkedPopups.Remove(sender);
        combo.GiftId = gift.Id;
        int count = Math.Max(gift.ComboCount ?? 1, combo.Popup.ComboCount);
        return gift with
        {
            AuthorChannelId = gift.AuthorChannelId ?? combo.Popup.AuthorChannelId,
            ComboCount = count > 1 ? count : null,
        };
    }

    private static void Set<TKey, TValue>(Dictionary<TKey, TValue> entries, TKey key, TValue value)
        where TKey : notnull
    {
        if (entries.Count >= MaxEntries)
        {
            entries.Clear();
        }

        entries[key] = value;
    }

    private sealed class Combo(GiftPopup popup)
    {
        public GiftPopup Popup { get; set; } = popup;

        public string? GiftId { get; set; }

        public GiftComboUpdatedEventArgs? ToEventArgs() =>
            GiftId is null
                ? null
                : new()
                {
                    GiftId = GiftId,
                    AuthorHandle = Popup.AuthorHandle,
                    AuthorChannelId = Popup.AuthorChannelId,
                    GiftKey = Popup.GiftKey,
                    ComboCount = Popup.ComboCount,
                };
    }
}
