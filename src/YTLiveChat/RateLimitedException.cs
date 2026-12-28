using System.Diagnostics.CodeAnalysis;
using System.Net.Http.Headers;

namespace YTLiveChat;

/// <summary>
/// YouTube answers this address with "too many requests" (HTTP 429). It limits addresses rather than programs, so
/// a server that shares its address with others can meet it without having asked much itself.
/// </summary>
/// <param name="retryAfter">The answer's <c>Retry-After</c> header, or null when YouTube named no time.</param>
[SuppressMessage(
    "Design",
    "CA1032:Implement standard exception constructors",
    Justification = "The message is always the same; only the time differs."
)]
public sealed class RateLimitedException(RetryConditionHeaderValue? retryAfter)
#if NET
    : HttpRequestException(
        "YouTube limits requests from this address (429).",
        inner: null,
        System.Net.HttpStatusCode.TooManyRequests
    )
#else
    : HttpRequestException("YouTube limits requests from this address (429).")
#endif
{
    /// <summary>Gets when YouTube allows the next request, or null when it named no time.</summary>
    public RetryConditionHeaderValue? RetryAfter { get; } = retryAfter;
}
