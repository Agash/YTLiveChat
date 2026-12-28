using System.Text.Json;

namespace YTLiveChat.Internal;

/// <summary>How long to wait after a request to YouTube failed.</summary>
internal static class RequestBackoff
{
    private static readonly TimeSpan _first = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan _longest = TimeSpan.FromSeconds(30);

    // A limited address stays limited for minutes, and asking again soon keeps it limited.
    private static readonly TimeSpan _firstLimited = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan _longestLimited = TimeSpan.FromMinutes(5);

    /// <summary>
    /// The wait before the next request: doubled with each attempt, longer for an address YouTube limits, and never
    /// shorter than the time YouTube names.
    /// </summary>
    /// <param name="attempt">How many requests failed in a row, from 1.</param>
    /// <param name="error">The last failure.</param>
    /// <param name="now">The current time, for a <c>Retry-After</c> given as a date.</param>
    /// <returns>The wait.</returns>
    public static TimeSpan DelayFor(int attempt, Exception error, DateTimeOffset now)
    {
        var limited = error as RateLimitedException;
        TimeSpan first = limited is null ? _first : _firstLimited;
        TimeSpan longest = limited is null ? _longest : _longestLimited;
        double seconds = Math.Min(
            first.TotalSeconds * Math.Pow(2, attempt - 1),
            longest.TotalSeconds
        );
        // Up to a fifth more or less, so clients that failed together do not come back together.
        double spread = 0.8 + ((Guid.NewGuid().GetHashCode() & 0xFFFF) / 65535d * 0.4);
        var delay = TimeSpan.FromSeconds(seconds * spread);
        TimeSpan? named = limited?.RetryAfter?.Delta ?? (limited?.RetryAfter?.Date - now);
        return named > delay ? named.Value : delay;
    }

    /// <summary>
    /// Whether asking again can help: the connection, the status, the time limit or the content of the answer failed.
    /// </summary>
    public static bool IsPassing(Exception error, CancellationToken cancellationToken) =>
        !cancellationToken.IsCancellationRequested
        && error
            is HttpRequestException
                or JsonException
                or OperationCanceledException
                or LiveChatException { Failure: LiveChatFailure.UnexpectedAnswer };
}
