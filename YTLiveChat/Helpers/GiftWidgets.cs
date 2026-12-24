using YTLiveChat.Models.Response;
using Action = YTLiveChat.Models.Response.Action;

namespace YTLiveChat.Helpers;

/// <summary>A gift's popup: who sent which gift, and how many times so far in the combo.</summary>
internal sealed record GiftPopup(
    string Id,
    string AuthorHandle,
    string? AuthorChannelId,
    string? GiftKey,
    int ComboCount
);

/// <summary>
/// Reads the widgets YouTube shows with a Jewels gift. Observed 2026-12: every gift comes with a popup
/// (<c>giftAttributionItemViewModel</c>, its own id) next to its chat message, and each further tap on Combo only
/// raises the popup's <c>comboCount</c>; a gift from 100 Jewels up is pinned to the ticker as a
/// <c>liveChatTickerSponsorItemRenderer</c> around a paid sticker with no amount, under the chat message's id, and some
/// bigger gifts play an animation over chat (<c>giftOverlayItemViewModel</c>, also under the message's id).
/// </summary>
internal static class GiftWidgets
{
    public static GiftPopup? ToGiftPopup(this Action action)
    {
        InteractivityWidgetContent? content = Contents(action)
            .FirstOrDefault(c => c.GiftAttributionItemViewModel is not null);
        GiftAttributionItemViewModel? popup = content?.GiftAttributionItemViewModel;
        string? handle = popup?.AuthorName?.Content?.Trim();
        if (string.IsNullOrWhiteSpace(popup?.Id) || string.IsNullOrEmpty(handle))
        {
            return null;
        }

        return new GiftPopup(
            popup!.Id!,
            handle!,
            content!.ElementRenderer?.CompatibilityOptions?.LiveChatAuthorExternalChannelId,
            Parser.GiftKeyFromImage(popup.AttributionImage?.Sources?.FirstOrDefault()?.Url),
            Math.Max(popup.ComboCount ?? 1, 1)
        );
    }

    /// <summary>The chat message id of a gift whose animation plays over chat.</summary>
    public static string? ToGiftOverlayId(this Action action) =>
        Contents(action)
            .Select(c => c.GiftOverlayItemViewModel?.Id)
            .FirstOrDefault(id => !string.IsNullOrWhiteSpace(id));

    // A big gift's action carries the animation as its widget and the popup as the companion.
    private static IEnumerable<InteractivityWidgetContent> Contents(Action action)
    {
        foreach (
            InteractivityWidgetAction? widget in new[]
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

    /// <summary>
    /// A gift pinned to the ticker, null for any other action. A Super Sticker's ticker has its own
    /// renderer and an amount, so a sponsor ticker around a sticker with no amount is a Jewels gift.
    /// </summary>
    public static PinnedGift? ToPinnedGift(this Action action)
    {
        LiveChatTickerSponsorItemRenderer? ticker = action
            .AddLiveChatTickerItemAction
            ?.Item
            ?.LiveChatTickerSponsorItemRenderer;
        LiveChatPaidStickerRenderer? sticker = ticker
            ?.ShowItemEndpoint
            ?.ShowLiveChatItemEndpoint
            ?.Renderer
            ?.LiveChatPaidStickerRenderer;
        if (
            sticker is null
            || sticker.PurchaseAmountText is not null
            || string.IsNullOrWhiteSpace(ticker!.Id)
            || ticker.DurationSec <= 0
        )
        {
            return null;
        }

        return new PinnedGift(
            ticker.Id!,
            TimeSpan.FromSeconds(
                ticker.FullDurationSec > 0 ? ticker.FullDurationSec : ticker.DurationSec
            ),
            ticker.AuthorExternalChannelId ?? sticker.AuthorExternalChannelId,
            [
                .. (sticker.BackgroundGradient?.Colors ?? []).Select(static color =>
                    color.ToHex6Color()!
                ),
            ]
        );
    }
}
