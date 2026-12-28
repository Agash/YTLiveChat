using System.Text.Json;
using YTLiveChat.Events;
using YTLiveChat.Reading;
using YTLiveChat.Wire;

namespace YTLiveChat.Internal;

/// <summary>Turns the changes of one stream's chat into events, and keeps what later changes build on.</summary>
internal sealed class ChatActionReader(string videoId, SessionContext session)
{
    // A chat opened again repeats its last messages, some 200 at most.
    private const int RememberedItems = 1024;

    private readonly Dictionary<string, PollItem> _openPolls = [with(StringComparer.Ordinal)];
    private readonly GiftComboTracker _gifts = new();
    private readonly HashSet<(string Id, bool IsTicker)> _seen = [];
    private readonly Queue<(string Id, bool IsTicker)> _seenOrder = new();

    /// <summary>Raises the events of an answer.</summary>
    public void Read(ChatResponse response)
    {
        foreach (
            JsonElement raw in response.ContinuationContents?.LiveChatContinuation?.Actions ?? []
        )
        {
            Read(raw);
        }

        foreach (EntityMutation mutation in EntityReader.Read(response))
        {
            Read(mutation);
        }
    }

    private void Read(JsonElement raw)
    {
        ChatAction? action = null;
        try
        {
            action = raw.Deserialize(WireJson.Default.ChatAction);
        }
        catch (JsonException exception)
        {
            session.Logger.ActionUnreadable(exception, videoId);
        }

        ChatItem? item = null;
        if (action is not null)
        {
            DateTimeOffset now = session.Time.GetUtcNow();
            item = ChatItemReader.Read(action, now);
            if (item is not null && IsNew(item.Id, item.IsTicker))
            {
                session.Emit(new ChatReceivedEventArgs { ChatItem = item });
            }

            ReadGifts(action);
            ReadPolls(action);
            ReadOthers(action, now);
        }

        session.Emit(new RawActionReceivedEventArgs { RawAction = raw, ParsedChatItem = item });
    }

    private void ReadGifts(ChatAction action)
    {
        if (GiftReader.PinOf(action) is { } pin)
        {
            _gifts.Pinned(pin);
        }

        foreach (WidgetContent widget in GiftReader.Widgets(action))
        {
            if (widget.GiftOverlayItemViewModel?.Id is { } overlay)
            {
                _gifts.ShownOverChat(overlay);
            }

            if (GiftReader.PopupOf(widget) is { } popup && _gifts.Popup(popup) is { } combo)
            {
                session.Emit(combo);
            }
        }

        if (
            GiftReader.Read(action.AddChatItemAction?.Item) is { } gift
            && IsNew(gift.Id, isTicker: false)
        )
        {
            session.Emit(new GiftReceivedEventArgs { Gift = _gifts.Complete(gift) });
        }
    }

    // The action that closes a poll names only its id, so the last update is kept for the result.
    private void ReadPolls(ChatAction action)
    {
        if (PollReader.Read(action) is { } poll)
        {
            _openPolls[poll.PollId] = poll;
            session.Emit(new PollUpdatedEventArgs { Poll = poll });
        }

        if (action.CloseLiveChatActionPanelAction?.TargetPanelId is { } closed)
        {
            _ = _openPolls.TryGetValue(closed, out PollItem? final);
            _ = _openPolls.Remove(closed);
            session.Emit(new PollClosedEventArgs { PollId = closed, FinalPoll = final });
        }
    }

    private void ReadOthers(ChatAction action, DateTimeOffset now)
    {
        EventArgs? args = action switch
        {
            { RemoveChatItemAction.TargetItemId: { } item } => new ChatItemDeletedEventArgs
            {
                ItemId = item,
            },
            { RemoveChatItemByAuthorAction.ExternalChannelId: { } author } =>
                new ChatItemsDeletedByAuthorEventArgs { ChannelId = author },
            { MarkChatItemsByAuthorAsDeletedAction.ExternalChannelId: { } author } =>
                new ChatItemsDeletedByAuthorEventArgs { ChannelId = author },
            { ReplaceChatItemAction: { TargetItemId: { } item } replaced } =>
                new ChatItemReplacedEventArgs
                {
                    ItemId = item,
                    Replacement = replaced.ReplacementItem is { } replacement
                        ? ChatItemReader.Read(replacement, ticker: null, now)
                        : null,
                },
            { RemoveBannerForLiveChatCommand.TargetActionId: { } banner } =>
                new BannerRemovedEventArgs { ActionId = banner },
            _ when BannerReader.Read(action, now) is { } banner => new BannerAddedEventArgs
            {
                Banner = banner,
            },
            _ when NoticeReader.ReadEngagement(action.AddChatItemAction?.Item, now) is { } notice =>
                new EngagementMessageReceivedEventArgs { Engagement = notice },
            _ when NoticeReader.ReadModeChange(action.AddChatItemAction?.Item, now) is { } change =>
                new ChatModeChangedEventArgs { Change = change },
            _ => null,
        };
        if (args is not null)
        {
            session.Emit(args);
        }
    }

    private void Read(EntityMutation mutation)
    {
        session.Emit(new EntityMutationReceivedEventArgs { Mutation = mutation });
        try
        {
            if (EntityReader.ToCreatorGoal(mutation) is { } goal)
            {
                session.Emit(new CreatorGoalReceivedEventArgs { CreatorGoal = goal });
            }
            else if (EntityReader.ToReactions(mutation) is { } reactions)
            {
                session.Emit(new ReactionsReceivedEventArgs { Reactions = reactions });
            }
            else if (EntityReader.ToReplyCount(mutation) is { } replies)
            {
                session.Emit(new ReplyCountReceivedEventArgs { ReplyCount = replies });
            }
        }
        catch (JsonException exception)
        {
            session.Logger.EntityUnreadable(exception, videoId, mutation.PayloadType);
        }
    }

    private bool IsNew(string id, bool isTicker)
    {
        if (!_seen.Add((id, isTicker)))
        {
            return false;
        }

        _seenOrder.Enqueue((id, isTicker));
        if (_seenOrder.Count > RememberedItems)
        {
            _ = _seen.Remove(_seenOrder.Dequeue());
        }

        return true;
    }
}
