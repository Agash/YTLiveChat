using System.Net.Http.Headers;
using System.Text.Json;
using YTLiveChat.Internal;
using YTLiveChat.Tests.TestData;

namespace YTLiveChat.Tests.Internal;

[TestClass]
public sealed class RequestBackoffTests
{
    [TestMethod]
    [DataRow(1, 1)]
    [DataRow(3, 4)]
    [DataRow(9, 30)]
    [DataRow(5000, 30)]
    public void DelayFor_FailedRequest_DoublesUpToHalfAMinute(int attempt, int seconds) =>
        AssertAbout(
            seconds,
            RequestBackoff.DelayFor(attempt, new HttpRequestException("reset"), Fixtures.Now)
        );

    [TestMethod]
    [DataRow(1, 30)]
    [DataRow(3, 120)]
    [DataRow(9, 300)]
    public void DelayFor_LimitedAddress_WaitsLonger(int attempt, int seconds) =>
        AssertAbout(
            seconds,
            RequestBackoff.DelayFor(
                attempt,
                new RateLimitedException(retryAfter: null),
                Fixtures.Now
            )
        );

    [TestMethod]
    public void DelayFor_NamedTime_IsNeverUndercut()
    {
        RetryConditionHeaderValue inTenMinutes = new(TimeSpan.FromMinutes(10));
        RetryConditionHeaderValue atTenPast = new(Fixtures.Now.AddMinutes(10));

        Assert.AreEqual(
            TimeSpan.FromMinutes(10),
            RequestBackoff.DelayFor(1, new RateLimitedException(inTenMinutes), Fixtures.Now)
        );
        Assert.AreEqual(
            TimeSpan.FromMinutes(10),
            RequestBackoff.DelayFor(1, new RateLimitedException(atTenPast), Fixtures.Now)
        );
    }

    [TestMethod]
    public void IsPassing_TellsFailuresOfARequestFromLastingOnes()
    {
        Assert.IsTrue(RequestBackoff.IsPassing(new HttpRequestException(), CancellationToken.None));
        Assert.IsTrue(
            RequestBackoff.IsPassing(
                new RateLimitedException(retryAfter: null),
                CancellationToken.None
            )
        );
        Assert.IsTrue(RequestBackoff.IsPassing(new JsonException(), CancellationToken.None));
        Assert.IsTrue(
            RequestBackoff.IsPassing(new TaskCanceledException(), CancellationToken.None)
        );
        Assert.IsFalse(
            RequestBackoff.IsPassing(
                new LiveChatException(LiveChatFailure.MembersOnly, "x"),
                CancellationToken.None
            )
        );
        Assert.IsFalse(
            RequestBackoff.IsPassing(
                new TaskCanceledException(),
                new CancellationToken(canceled: true)
            )
        );
    }

    // Up to a fifth more or less.
    private static void AssertAbout(int seconds, TimeSpan delay) =>
        Assert.IsInRange(seconds * 0.8, seconds * 1.2, delay.TotalSeconds);
}
