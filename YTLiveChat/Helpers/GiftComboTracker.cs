using YTLiveChat.Contracts.Models;
using YTLiveChat.Contracts.Services;

namespace YTLiveChat.Helpers;

/// <summary>
/// Joins a Jewels gift's chat message with its widgets. The popup has an id of its own, so it is matched to the gift by
/// sender and gift key; it may come before the message (usual, in the same response) or after it. The ticker pin and
/// the animation over chat carry the message's id and come before it. One tracker per chat connection.
/// </summary>
internal sealed class GiftComboTracker
{
    // Bounds the state of a long stream; a combo lasts seconds, so dropping old entries loses nothing in practice.
    private const int MaxEntries = 1024;

    private readonly Dictionary<string, PopupEntry> _popups = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Handle, string? Key), PopupEntry> _unlinkedPopups = [];
    private readonly Dictionary<(string Handle, string? Key), string> _giftsWithoutPopup = [];
    private readonly Dictionary<string, PinnedGift> _pins = new(StringComparer.Ordinal);
    private readonly HashSet<string> _overlays = new(StringComparer.Ordinal);

    public void Reset()
    {
        _popups.Clear();
        _unlinkedPopups.Clear();
        _giftsWithoutPopup.Clear();
        _pins.Clear();
        _overlays.Clear();
    }

    public void Pinned(PinnedGift pin)
    {
        Bound(_pins);
        _pins[pin.Id] = pin;
    }

    public void ShownOverChat(string giftId)
    {
        if (_overlays.Count >= MaxEntries)
        {
            _overlays.Clear();
        }

        _ = _overlays.Add(giftId);
    }

    /// <summary>Records a popup; returns the combo's new total when it grew for a gift already reported.</summary>
    public GiftComboUpdatedEventArgs? Popup(GiftPopup popup)
    {
        (string, string?) sender = (popup.AuthorHandle, popup.GiftKey);
        if (_popups.TryGetValue(popup.Id, out PopupEntry? known))
        {
            if (popup.ComboCount <= known.Count)
            {
                return null;
            }

            known.Count = popup.ComboCount;
            return known.GiftId is null ? null : Combo(known);
        }

        Bound(_popups);
        PopupEntry entry = new(popup);
        _popups[popup.Id] = entry;
        if (_giftsWithoutPopup.TryGetValue(sender, out string? giftId))
        {
            _ = _giftsWithoutPopup.Remove(sender);
            entry.GiftId = giftId;
            return entry.Count > 1 ? Combo(entry) : null;
        }

        Bound(_unlinkedPopups);
        _unlinkedPopups[sender] = entry;
        return null;
    }

    /// <summary>Adds what the widgets told about <paramref name="gift"/> before its message came.</summary>
    public void Complete(GiftItem gift)
    {
        if (_pins.TryGetValue(gift.Id, out PinnedGift? pin))
        {
            _ = _pins.Remove(gift.Id);
            gift.TickerDuration = pin.Duration;
            gift.AuthorChannelId ??= pin.AuthorChannelId;
            gift.BackgroundColors = pin.BackgroundColors;
        }

        gift.ShowsOverChat = _overlays.Remove(gift.Id);

        (string, string?) sender = (gift.AuthorHandle, gift.GiftKey);
        if (_unlinkedPopups.TryGetValue(sender, out PopupEntry? popup))
        {
            _ = _unlinkedPopups.Remove(sender);
            popup.GiftId = gift.Id;
            gift.AuthorChannelId ??= popup.AuthorChannelId;
            if (popup.Count > 1)
            {
                gift.ComboCount = Math.Max(gift.ComboCount ?? 1, popup.Count);
            }

            return;
        }

        Bound(_giftsWithoutPopup);
        _giftsWithoutPopup[sender] = gift.Id;
    }

    private static GiftComboUpdatedEventArgs Combo(PopupEntry entry) =>
        new()
        {
            GiftId = entry.GiftId!,
            AuthorHandle = entry.AuthorHandle,
            AuthorChannelId = entry.AuthorChannelId,
            GiftKey = entry.GiftKey,
            ComboCount = entry.Count,
        };

    private static void Bound<TKey, TValue>(Dictionary<TKey, TValue> entries)
        where TKey : notnull
    {
        if (entries.Count >= MaxEntries)
        {
            entries.Clear();
        }
    }

    private sealed class PopupEntry(GiftPopup popup)
    {
        public string AuthorHandle { get; } = popup.AuthorHandle;

        public string? AuthorChannelId { get; } = popup.AuthorChannelId;

        public string? GiftKey { get; } = popup.GiftKey;

        public int Count { get; set; } = popup.ComboCount;

        public string? GiftId { get; set; }
    }
}
