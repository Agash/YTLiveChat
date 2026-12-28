using System.Globalization;
using YTLiveChat.Wire;

namespace YTLiveChat.Reading;

/// <summary>
/// Reads gifts paid with Jewels. Observed 2026-12: every gift comes with a popup of its own id next to its chat
/// message, and each further tap on Combo only raises the popup's count; a gift from 100 Jewels up is pinned to the
/// ticker as a sticker without an amount, under the chat message's id, and some bigger ones play an animation over the
/// chat, also under the message's id.
/// </summary>
internal static class GiftReader
{
    private const string SentPrefix = "sent ";
    private const string ComboPrefix = "comboed x";
    private const string PriceMarker = " for ";
    private const string DescriptionMarker = " sent a gift, ";

    /// <summary>The gift in a container; null when it holds something else.</summary>
    public static GiftItem? Read(ItemContainer? container)
    {
        if (container?.GiftMessageViewModel is not { Id: { } id } gift)
        {
            return null;
        }

        string text = gift.Text?.Content ?? string.Empty;
        (int? combo, string? name, int? jewels) = ReadSentence(text);
        // The image's description names every gift the same way: "@handle sent a gift, Heart".
        if (
            gift.GiftImageA11yLabel is { } description
            && description.LastIndexOf(DescriptionMarker, StringComparison.Ordinal)
                is >= 0
                    and var at
        )
        {
            name = description[(at + DescriptionMarker.Length)..].Trim();
        }

        ClientResource? icon = gift.Image?.Sources is [var source, ..]
            ? source.ClientResource
            : null;
        string handle = gift.AuthorName?.Content?.Trim() ?? string.Empty;
        return new GiftItem
        {
            Id = id,
            AuthorHandle = handle,
            AuthorAvatar = gift.AuthorAvatar?.AvatarViewModel?.Image.ToImage(handle),
            Text = text,
            GiftItemName = name,
            GiftKey = KeyOf(gift.GiftImage),
            JewelAmount = jewels,
            ComboCount = combo,
            GiftImage = gift.GiftImage.ToImage(name),
            GiftImageName = icon?.ImageName,
            GiftImageColor = Texts.ToHexColor(icon?.ImageColor),
        };
    }

    /// <summary>The gift popups and animations an action shows.</summary>
    public static IEnumerable<WidgetContent> Widgets(ChatAction action)
    {
        // A big gift's action carries the animation as its widget and the popup as the companion.
        foreach (
            WidgetAction? widget in new[]
            {
                action.AddInteractivityWidgetAction,
                action.UpdateOrAddInteractivityWidgetAction,
            }
        )
        {
            if (widget?.WidgetRenderer?.InteractivityWidgetRenderer?.Content is { } main)
            {
                yield return main;
            }

            if (
                widget?.CompanionWidgetRenderer?.InteractivityWidgetRenderer?.Content is
                { } companion
            )
            {
                yield return companion;
            }
        }
    }

    /// <summary>The popup in a widget; null when it is something else.</summary>
    public static GiftPopup? PopupOf(WidgetContent widget) =>
        widget.GiftAttributionItemViewModel is { Id: { } id } popup
        && popup.AuthorName?.Content?.Trim() is { Length: > 0 } handle
            ? new GiftPopup(
                id,
                handle,
                widget.ElementRenderer?.CompatibilityOptions?.LiveChatAuthorExternalChannelId,
                KeyOf(popup.AttributionImage),
                Math.Max(popup.ComboCount ?? 1, 1)
            )
            : null;

    /// <summary>
    /// A gift pinned to the ticker; null for anything else. A Super Sticker has an amount, a gift does not.
    /// </summary>
    public static PinnedGift? PinOf(ChatAction action) =>
        ChatItemReader.TickerOf(action) is { Id: { } id, DurationSec: > 0 } ticker
        && ticker.ShowItemEndpoint?.ShowLiveChatItemEndpoint?.Renderer?.LiveChatPaidStickerRenderer
            is { PurchaseAmountText: null } card
            ? new PinnedGift(
                id,
                TimeSpan.FromSeconds(Math.Max(ticker.FullDurationSec, ticker.DurationSec)),
                ticker.AuthorExternalChannelId ?? card.AuthorExternalChannelId,
                [.. (card.BackgroundGradient?.Colors ?? []).Select(Texts.ToHexColor)]
            )
            : null;

    // The file names the gift the same way in every language:
    // ".../pdg/gift/assets/sparkles_v2_320x320.png=w480-h480" is "sparkles", "gold_coin.png" is "gold_coin".
    private static string? KeyOf(ImageNode? image)
    {
        const string Marker = "/gift/assets/";
        string? url = image?.Sources is [var source, ..] ? source.Url : null;
        int at = url?.IndexOf(Marker, StringComparison.Ordinal) ?? -1;
        if (url is null || at < 0)
        {
            return null;
        }

        string file = url[(at + Marker.Length)..];
        int end = file.AsSpan().IndexOfAny('.', '=', '?');
        string[] words = (end < 0 ? file : file[..end]).Split('_');
        int count = words.Length;
        while (count > 1 && IsVariant(words[count - 1]))
        {
            count--;
        }

        return string.Join("_", words, 0, count);
    }

    // A revision ("v2") or a size ("320x320") at the end of a file name.
    private static bool IsVariant(string word) =>
        (word is ['v', .. var revision] && IsNumber(revision))
        || (word.Split('x') is [var width, var height] && IsNumber(width) && IsNumber(height));

    private static bool IsNumber(string text) => ToNumber(text) is not null;

    private static int? ToNumber(string text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int number)
            ? number
            : null;

    // "sent Heart", "sent Ghost for 40 Jewels" or "comboed x3 Yes for 6 Jewels", which names the price of all three.
    private static (int? Combo, string? Name, int? Jewels) ReadSentence(string text)
    {
        int? combo = null;
        string? name = text.After(SentPrefix);
        if (
            text.After(ComboPrefix) is { } repeated
            && repeated.Split([' '], 2) is [var count, var rest]
        )
        {
            combo = ToNumber(count);
            name = combo is null ? null : rest;
        }

        return
            name is not null
            && name.LastIndexOf(PriceMarker, StringComparison.Ordinal) is > 0 and var at
            && name[(at + PriceMarker.Length)..].Split(' ') is [var price, "Jewel" or "Jewels"]
            && ToNumber(price) is { } jewels
            ? (combo, name[..at], jewels)
            : (combo, name, null);
    }
}
