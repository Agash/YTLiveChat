using YTLiveChat.Reading;
using YTLiveChat.Tests.TestData;

namespace YTLiveChat.Tests.Reading;

[TestClass]
public sealed class PollReaderTests
{
    [TestMethod]
    public void Read_NewPoll_IsMarkedNewWithoutVotes()
    {
        PollItem? poll = PollReader.Read(Fixtures.Action(PollSamples.OpenedByOwner));

        Assert.IsNotNull(poll);
        Assert.AreEqual("token-14", poll.PollId);
        Assert.IsTrue(poll.IsNew);
        Assert.AreEqual("A or B?", poll.Question.ToPlainText());
        Assert.AreEqual("@channel4", poll.CreatorHandle);
        Assert.AreEqual(0, poll.TotalVotes);
        Assert.AreSequenceEqual(["A", "B"], poll.Choices.Select(static c => c.Text.ToPlainText()));
        Assert.IsTrue(poll.Choices.All(static c => c.VoteRatio == 0));
    }

    [TestMethod]
    public void Read_PollWithoutAQuestion_HasNone()
    {
        PollItem? poll = PollReader.Read(Fixtures.Action(PollSamples.Opened));

        Assert.IsNotNull(poll);
        Assert.IsEmpty(poll.Question);
        Assert.AreEqual("LIVE_CHAT_POLL_TYPE_CREATOR", poll.PollType);
        Assert.AreEqual("@channel5", poll.CreatorHandle);
    }

    [TestMethod]
    public void Read_Updates_HaveTheVotesSoFar()
    {
        (string Json, int Votes, double Wall, double Floor)[] cases =
        [
            (PollSamples.WithoutVotes, 0, 0, 0),
            (PollSamples.HalfWay, 1301, 0.4547, 0.5452),
            (PollSamples.AtTheEnd, 1972, 0.4680, 0.5319),
        ];
        foreach ((string json, int votes, double wall, double floor) in cases)
        {
            PollItem? poll = PollReader.Read(Fixtures.Action(json));
            Assert.IsNotNull(poll);
            Assert.IsFalse(poll.IsNew);
            Assert.AreEqual(votes, poll.TotalVotes);
            Assert.AreEqual(wall, poll.Choices[0].VoteRatio, 0.001);
            Assert.AreEqual(floor, poll.Choices[1].VoteRatio, 0.001);
        }
    }

    [TestMethod]
    public void Read_OtherAction_IsNoPoll() =>
        Assert.IsNull(PollReader.Read(Fixtures.Action(MessageSamples.Removed)));
}
