using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Logging.Abstractions;
using YTLiveChat.Contracts;
using YTLiveChat.Models;
using YTLiveChat.Services;

namespace YTLiveChat.Tests.Services;

[TestClass]
public sealed class RequestBackoffTests
{
    private static readonly DateTimeOffset s_now = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

    [TestMethod]
    [DataRow(1, 1)]
    [DataRow(3, 4)]
    [DataRow(9, 30)]
    public void DelayFor_FailedRequest_DoublesUpToHalfAMinute(int attempt, int seconds) =>
        AssertAbout(
            seconds,
            RequestBackoff.DelayFor(attempt, new HttpRequestException("reset"), s_now)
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
                new InvalidOperationException("page", new RateLimitedException(retryAfter: null)),
                s_now
            )
        );

    [TestMethod]
    public void DelayFor_NamedTime_IsNeverUndercut()
    {
        RetryConditionHeaderValue inTenMinutes = new(TimeSpan.FromMinutes(10));
        RetryConditionHeaderValue atTenPast = new(s_now.AddMinutes(10));

        Assert.AreEqual(
            TimeSpan.FromMinutes(10),
            RequestBackoff.DelayFor(1, new RateLimitedException(inTenMinutes), s_now)
        );
        Assert.AreEqual(
            TimeSpan.FromMinutes(10),
            RequestBackoff.DelayFor(1, new RateLimitedException(atTenPast), s_now)
        );
    }

    [TestMethod]
    public async Task GetLiveChatAsync_TooManyRequests_ThrowsWithTheNamedTime()
    {
        using StatusHandler handler = new(HttpStatusCode.TooManyRequests);
        RateLimitedException error = await Assert.ThrowsExactlyAsync<RateLimitedException>(() =>
            Request(handler)
        );

        Assert.AreEqual(HttpStatusCode.TooManyRequests, error.StatusCode);
        Assert.AreEqual(TimeSpan.FromSeconds(90), error.RetryAfter?.Delta);
    }

    [TestMethod]
    public async Task GetLiveChatAsync_Refused_ThrowsTheStatus()
    {
        using StatusHandler handler = new(HttpStatusCode.Forbidden);
        HttpRequestException error = await Assert.ThrowsExactlyAsync<HttpRequestException>(() =>
            Request(handler)
        );

        Assert.AreEqual(HttpStatusCode.Forbidden, error.StatusCode);
    }

    private static async Task Request(HttpMessageHandler handler)
    {
        using HttpClient http = new(handler, disposeHandler: false)
        {
            BaseAddress = new Uri("https://www.youtube.com"),
        };
        YTHttpClient client = new(http, NullLogger<YTHttpClient>.Instance);
        _ = await client.GetLiveChatAsync(
            new FetchOptions
            {
                ApiKey = "key",
                ClientVersion = "2.0",
                Continuation = "token",
                LiveId = "limited0001",
            }
        );
    }

    // The jitter is a fifth in either direction.
    private static void AssertAbout(int seconds, TimeSpan delay) =>
        Assert.IsInRange(seconds * 0.8, seconds * 1.2, delay.TotalSeconds);

    private sealed class StatusHandler(HttpStatusCode status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            HttpResponseMessage response = new(status);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(90));
            return Task.FromResult(response);
        }
    }
}
