using System.Text.Json;
using YTLiveChat.Wire;

namespace YTLiveChat.Reading;

/// <summary>Reads the state YouTube keeps beside the chat.</summary>
internal static class EntityReader
{
    /// <summary>The changes in an answer, which carries them at its top or beside the chat.</summary>
    public static IEnumerable<EntityMutation> Read(ChatResponse response) =>
        Read(response.FrameworkUpdates)
            .Concat(Read(response.ContinuationContents?.FrameworkUpdates));

    /// <summary>
    /// The goal in a change; null when it is something else. Observed 2026-11-17 over whole goals: the state is
    /// CREATOR_GOAL_STATE_ACTIVE, then CREATOR_GOAL_STATE_COMPLETE when reached or CREATOR_GOAL_STATE_NOT_ACHIEVED when
    /// its time ran out.
    /// </summary>
    public static CreatorGoalItem? ToCreatorGoal(EntityMutation mutation) =>
        mutation is { IsDelete: false, PayloadType: "creatorGoalEntity" }
        && mutation.Payload.Deserialize(WireJson.Default.CreatorGoalEntity) is { } goal
            ? new CreatorGoalItem
            {
                GoalId = goal.GoalId ?? mutation.EntityKey,
                EntityKey = mutation.EntityKey,
                State = goal.CreatorGoalState switch
                {
                    "CREATOR_GOAL_STATE_ACTIVE" => CreatorGoalState.Active,
                    "CREATOR_GOAL_STATE_COMPLETE" => CreatorGoalState.Achieved,
                    "CREATOR_GOAL_STATE_NOT_ACHIEVED" => CreatorGoalState.NotAchieved,
                    _ => CreatorGoalState.Unknown,
                },
                RawState = goal.CreatorGoalState,
                CurrentCount = goal.CurrentGoalCount,
                TargetCount = goal.TotalGoalCount,
                EndsAt = goal.EndTimestampMs is { } end
                    ? DateTimeOffset.FromUnixTimeMilliseconds(end)
                    : null,
                Description = goal.GoalDescription?.Content,
                TargetText = goal.GoalTargetText?.Content,
                IsXpGoal = goal.IsXpGoal,
            }
            : null;

    /// <summary>The reactions in a change; null when it is something else.</summary>
    public static ReactionsItem? ToReactions(EntityMutation mutation) =>
        mutation is { IsDelete: false, PayloadType: "emojiFountainDataEntity" }
        && mutation.Payload.Deserialize(WireJson.Default.ReactionsEntity)
            is { ReactionBuckets: { } buckets } reactions
            ? new ReactionsItem
            {
                EntityKey = mutation.EntityKey,
                UpdatedAt = reactions.UpdateTimeUsec is { } time
                    ? Texts.ToTime(time, default)
                    : null,
                Buckets =
                [
                    .. buckets.Select(static bucket => new ReactionBucket
                    {
                        TotalReactions = bucket.TotalReactions,
                        Duration = TimeSpan.FromSeconds(bucket.Duration?.Seconds ?? 0),
                        IntensityScore = bucket.IntensityScore,
                        Reactions =
                        [
                            .. (bucket.ReactionsData ?? [])
                                .Where(static reaction => reaction.UnicodeEmojiId is not null)
                                .Select(static reaction => new ReactionCount
                                {
                                    Emoji = reaction.UnicodeEmojiId ?? string.Empty,
                                    Count = reaction.ReactionCount,
                                }),
                        ],
                    }),
                ],
            }
            : null;

    /// <summary>The number of replies in a change; null when it is something else.</summary>
    public static ReplyCountItem? ToReplyCount(EntityMutation mutation) =>
        mutation is { IsDelete: false, PayloadType: "replyCountEntity" }
        && mutation.Payload.Deserialize(WireJson.Default.ReplyCountEntity) is { } replies
            ? new ReplyCountItem
            {
                EntityKey = mutation.EntityKey,
                Count = replies.ReplyCountNumber,
            }
            : null;

    /// <summary>
    /// The stream's metadata in an answer to <c>updated_metadata</c>. Observed 2026-11-17: YouTube asks to come again
    /// after 5 seconds while live, 30 while waiting and 60 once the stream ended.
    /// </summary>
    public static StreamMetadataItem ReadMetadata(MetadataResponse response, string videoId)
    {
        StreamMetadataItem metadata = new() { VideoId = videoId };
        foreach (MetadataAction action in response.Actions ?? [])
        {
            metadata = action switch
            {
                { UpdateViewershipAction.ViewCount.VideoViewCountRenderer: { } views } =>
                    metadata with
                    {
                        IsLive = views.IsLive,
                        ViewerCount = views.IsLive ? views.OriginalViewCount : null,
                        ViewCount = views.IsLive ? null : views.OriginalViewCount,
                    },
                { UpdateDateTextAction: { } date } => metadata with
                {
                    DateText = date.DateText.ToPlainText(),
                },
                { UpdateTitleAction: { } title } => metadata with
                {
                    Title = title.Title.ToPlainText(),
                },
                { UpdateDescriptionAction: { } description } => metadata with
                {
                    Description = description.Description.ToPlainText(),
                },
                _ => metadata,
            };
        }

        foreach (EntityMutation mutation in Read(response.FrameworkUpdates))
        {
            if (
                mutation is { IsDelete: false, PayloadType: "likeCountEntity" }
                && mutation.Payload.Deserialize(WireJson.Default.LikeCountEntity) is { } likes
            )
            {
                metadata = metadata with { LikeCount = likes.LikeCountIfIndifferentNumber };
            }
        }

        return metadata;
    }

    private static IEnumerable<EntityMutation> Read(FrameworkUpdates? updates)
    {
        foreach (MutationNode mutation in updates?.EntityBatchUpdate?.Mutations ?? [])
        {
            bool isDelete = mutation.Type == "ENTITY_MUTATION_TYPE_DELETE";
            KeyValuePair<string, JsonElement> payload = mutation.Payload?.FirstOrDefault()
                ?? default;
            if (mutation.EntityKey is { Length: > 0 } key && (payload.Key is not null || isDelete))
            {
                yield return new EntityMutation
                {
                    EntityKey = key,
                    PayloadType = payload.Key ?? string.Empty,
                    IsDelete = isDelete,
                    Payload = payload.Value,
                };
            }
        }
    }
}
