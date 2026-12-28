using YTLiveChat.Contracts;

namespace YTLiveChat.Services;

/// <summary>How long to wait after a request to YouTube failed.</summary>
internal static class RequestBackoff
{
    private static readonly TimeSpan s_first = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan s_longest = TimeSpan.FromSeconds(30);

    // A limited address stays limited for minutes, and asking again soon keeps it limited.
    private static readonly TimeSpan s_firstLimited = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan s_longestLimited = TimeSpan.FromMinutes(5);

    private static readonly Random s_random = new();

    /// <summary>
    /// The wait before the next request: doubled with each attempt, longer for an address YouTube limits, and never
    /// shorter than the time YouTube names.
    /// </summary>
    /// <param name="attempt">How many requests failed in a row, from 1.</param>
    /// <param name="error">The last failure.</param>
    /// <param name="now">The current time, for a <c>Retry-After</c> given as a date.</param>
    public static TimeSpan DelayFor(int attempt, Exception error, DateTimeOffset now)
    {
        RateLimitedException? limited = Find<RateLimitedException>(error);
        TimeSpan first = limited is null ? s_first : s_firstLimited;
        TimeSpan longest = limited is null ? s_longest : s_longestLimited;
        double seconds = Math.Min(
            first.TotalSeconds * Math.Pow(2, attempt - 1),
            longest.TotalSeconds
        );
        double jitter;
        lock (s_random)
        {
            jitter = 0.8 + (s_random.NextDouble() * 0.4);
        }

        TimeSpan delay = TimeSpan.FromSeconds(seconds * jitter);
        TimeSpan? named = limited?.RetryAfter?.Delta ?? (limited?.RetryAfter?.Date - now);
        return named > delay ? named.Value : delay;
    }

    /// <summary>Whether the request itself failed (connection, status or timeout), as opposed to its content.</summary>
    public static bool IsRequestFailure(Exception error) =>
        Find<HttpRequestException>(error) is not null
        || Find<OperationCanceledException>(error) is not null;

    private static T? Find<T>(Exception? error)
        where T : Exception
    {
        for (; error is not null; error = error.InnerException)
        {
            if (error is T found)
            {
                return found;
            }
        }

        return null;
    }
}
