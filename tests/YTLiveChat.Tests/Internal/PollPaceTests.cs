using YTLiveChat.Internal;

namespace YTLiveChat.Tests.Internal;

[TestClass]
public sealed class PollPaceTests
{
    private static readonly YTLiveChatOptions _options = new();

    [TestMethod]
    public void Next_AnswerWithChanges_GoesBackToTheShortest() =>
        Assert.AreEqual(
            _options.RequestInterval,
            PollPace.Next(
                TimeSpan.FromSeconds(4),
                broughtAnything: true,
                TimeSpan.FromSeconds(10),
                _options
            )
        );

    [TestMethod]
    public void Next_EmptyAnswers_StretchByHalfUpToTheLongest()
    {
        List<double> waits = [];
        TimeSpan wait = _options.RequestInterval;
        for (int i = 0; i < 6; i++)
        {
            wait = PollPace.Next(wait, broughtAnything: false, TimeSpan.FromSeconds(10), _options);
            waits.Add(wait.TotalMilliseconds);
        }

        Assert.AreSequenceEqual([1500d, 2250d, 3375d, 5000d, 5000d, 5000d], waits);
    }

    [TestMethod]
    public void Next_ShorterTimeNamedByYouTube_IsTheLongest() =>
        Assert.AreEqual(
            TimeSpan.FromSeconds(2),
            PollPace.Next(
                TimeSpan.FromSeconds(4),
                broughtAnything: false,
                TimeSpan.FromSeconds(2),
                _options
            )
        );
}
