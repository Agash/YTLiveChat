using YTLiveChat.Wire;

namespace YTLiveChat.Reading;

/// <summary>Reads polls.</summary>
internal static class PollReader
{
    /// <summary>The poll an action opens or updates; null for any other action.</summary>
    public static PollItem? Read(ChatAction action)
    {
        PollRenderer? opened = action
            .ShowLiveChatActionPanelAction
            ?.PanelToShow
            ?.LiveChatActionPanelRenderer
            ?.Contents
            ?.PollRenderer;
        PollRenderer? poll = opened ?? action.UpdateLiveChatPollAction?.PollToUpdate?.PollRenderer;
        if (poll?.LiveChatPollId is not { } id)
        {
            return null;
        }

        PollHeaderRenderer? header = poll.Header?.PollHeaderRenderer;
        return new PollItem
        {
            PollId = id,
            Question = header?.PollQuestion.ToParts() ?? [],
            Choices =
            [
                .. (poll.Choices ?? []).Select(static choice => new PollChoice
                {
                    Text = choice.Text.ToParts(),
                    VoteRatio = choice.VoteRatio,
                }),
            ],
            // "@handle", " • ", "just now", " • ", "1,234 votes"
            CreatorHandle = header?.MetadataText.Handle(),
            TotalVotes = header?.MetadataText?.Runs is [_, .., var votes]
                ? Numbers.EnglishCount(votes.Text)
                : null,
            IsNew = opened is not null,
            PollType = header?.LiveChatPollType,
        };
    }
}
