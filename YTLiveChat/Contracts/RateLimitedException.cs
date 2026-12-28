using System.Net.Http.Headers;

namespace YTLiveChat.Contracts;

/// <summary>
/// YouTube answers this address with "too many requests" (HTTP 429). It limits addresses rather than programs, so
/// a server that shares its address with others can meet it without having asked much itself.
/// </summary>
public sealed class RateLimitedException : HttpRequestException
{
    /// <summary>Creates the exception from the answer's <c>Retry-After</c> header.</summary>
    /// <param name="retryAfter">The header, or null when YouTube named no time.</param>
    public RateLimitedException(RetryConditionHeaderValue? retryAfter)
#if NETSTANDARD2_1 || NETSTANDARD2_0
        : base("YouTube limits requests from this address (429).") => RetryAfter = retryAfter;
#else
        : base(
            "YouTube limits requests from this address (429).",
            inner: null,
            System.Net.HttpStatusCode.TooManyRequests
        ) => RetryAfter = retryAfter;
#endif

    /// <summary>Gets when YouTube allows the next request, or null when it named no time.</summary>
    public RetryConditionHeaderValue? RetryAfter { get; }
}
