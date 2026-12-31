using System.Text.Json;
using YTLiveChat.Reading;
using YTLiveChat.Tests.TestData;

namespace YTLiveChat.Tests.Reading;

[TestClass]
public sealed class EntityReaderTests
{
    // A Super Chat goal at 2 of 15 and a change of the reactions, recorded 2026-11-17.
    private static EntityMutation[] Recorded =>
        [.. EntityReader.Read(Fixtures.Response(Fixtures.Text("goal-and-reactions.json")))];

    [TestMethod]
    public void Read_RecordedAnswer_ListsEveryChangeWithItsType()
    {
        Assert.AreSequenceEqual(
            ["creatorGoalEntity", "emojiFountainDataEntity"],
            Recorded.Select(static m => m.PayloadType)
        );
        Assert.IsFalse(Recorded[0].IsDelete);
    }

    [TestMethod]
    public void ToCreatorGoal_RecordedGoal_HasStateCountsAndEnd()
    {
        CreatorGoalItem? goal = EntityReader.ToCreatorGoal(Recorded[0]);

        Assert.IsNotNull(goal);
        Assert.AreEqual("token-2", goal.GoalId);
        Assert.AreEqual(CreatorGoalState.Active, goal.State);
        Assert.AreEqual(2L, goal.CurrentCount);
        Assert.AreEqual(15L, goal.TargetCount);
        Assert.AreEqual(DateTimeOffset.FromUnixTimeMilliseconds(1794928167288), goal.EndsAt);
        Assert.AreEqual("A special stream", goal.Description);
        Assert.AreEqual("15 Super Chats", goal.TargetText);
        Assert.IsFalse(goal.IsXpGoal);
        Assert.IsNull(EntityReader.ToCreatorGoal(Recorded[1]));
    }

    [TestMethod]
    [DataRow("CREATOR_GOAL_STATE_ACTIVE", CreatorGoalState.Active)]
    [DataRow("CREATOR_GOAL_STATE_COMPLETE", CreatorGoalState.Achieved)]
    [DataRow("CREATOR_GOAL_STATE_NOT_ACHIEVED", CreatorGoalState.NotAchieved)]
    [DataRow("CREATOR_GOAL_STATE_SOMETHING_NEW", CreatorGoalState.Unknown)]
    public void ToCreatorGoal_EachState_IsKnown(string raw, CreatorGoalState state)
    {
        using var payload = JsonDocument.Parse(
            $$"""{"creatorGoalState":"{{raw}}","currentGoalCount":"10","totalGoalCount":"10","goalId":"g"}"""
        );
        EntityMutation mutation = new()
        {
            EntityKey = "k",
            PayloadType = "creatorGoalEntity",
            Payload = payload.RootElement,
        };

        CreatorGoalItem? goal = EntityReader.ToCreatorGoal(mutation);

        Assert.IsNotNull(goal);
        Assert.AreEqual(state, goal.State);
    }

    [TestMethod]
    public void ToReactions_RecordedReactions_HaveBuckets()
    {
        ReactionsItem? reactions = EntityReader.ToReactions(Recorded[1]);

        Assert.IsNotNull(reactions);
        Assert.HasCount(5, reactions.Buckets);
        Assert.AreEqual(7L, reactions.Buckets[1].TotalReactions);
        Assert.AreEqual(TimeSpan.FromSeconds(1), reactions.Buckets[1].Duration);
        Assert.AreEqual(0.75, reactions.Buckets[1].IntensityScore);
        Assert.AreSequenceEqual(
            [
                new ReactionCount { Emoji = "❤", Count = 5 },
                new ReactionCount { Emoji = "🎉", Count = 2 },
            ],
            reactions.Buckets[1].Reactions
        );
        Assert.IsNotNull(reactions.UpdatedAt);
    }

    [TestMethod]
    public void ReadMetadata_LiveStream_HasViewersAndTexts()
    {
        StreamMetadataItem metadata = Metadata("live");

        Assert.IsTrue(metadata.IsLive);
        Assert.AreEqual(2310L, metadata.ViewerCount);
        Assert.IsNull(metadata.ViewCount);
        Assert.IsFalse(string.IsNullOrEmpty(metadata.Title));
        Assert.IsNotNull(metadata.Description);
        Assert.IsNotNull(metadata.DateText);
        Wire.ContinuationData? next = Fixtures
            .Metadata("metadata-live.json")
            .Continuation?.TimedContinuationData;
        Assert.IsNotNull(next);
        Assert.AreEqual(5000, next.TimeoutMs);
    }

    [TestMethod]
    public void ReadMetadata_EndedStream_HasViewsOnly()
    {
        StreamMetadataItem metadata = Metadata("ended");

        Assert.IsFalse(metadata.IsLive);
        Assert.IsNull(metadata.ViewerCount);
    }

    [TestMethod]
    public void ReadMetadata_WaitingRoom_HasLikes() =>
        Assert.AreEqual(6235L, Metadata("waiting").LikeCount);

    [TestMethod]
    [DataRow("waiting", false)]
    [DataRow("live", true)]
    [DataRow("ended", false)]
    public void IsBroadcasting_Metadata_TellsTheStreamsState(string state, bool isLive) =>
        Assert.AreEqual(isLive, LiveState.IsBroadcasting(Metadata(state)));

    [TestMethod]
    [DataRow("player-waiting.json", false)]
    [DataRow("player-live.json", true)]
    [DataRow("player-ended.json", false)]
    [DataRow("player-sign-in-check.json", null)]
    public void IsBroadcasting_Player_TellsTheStreamsStateUnlessRefused(
        string file,
        bool? isLive
    ) => Assert.AreEqual(isLive, LiveState.IsBroadcasting(Fixtures.Player(file)));

    [TestMethod]
    [DataRow("player-waiting.json", false)]
    [DataRow("player-live.json", true)]
    [DataRow("player-ended.json", false)]
    [DataRow("player-sign-in-check.json", false)]
    public void StartedAt_Player_IsToldOnlyWhileLive(string file, bool isTold) =>
        Assert.AreEqual(isTold, LiveState.StartedAt(Fixtures.Player(file)) is not null);

    private static StreamMetadataItem Metadata(string state) =>
        EntityReader.ReadMetadata(Fixtures.Metadata($"metadata-{state}.json"), "video");
}
