namespace YTLiveChat.Internal;

/// <summary>
/// How long to wait between two chat requests. Measured 2026-11-17 on chats with 25,000, 900 and 50 viewers: YouTube
/// answers every request with a time of 10 seconds, the longest its own page waits between push notifications; a message
/// is already 1.6 to 2.7 seconds old when it can first be read; and a quiet chat has nothing new on almost every request
/// (166 and 170 of 171). So a request that brings nothing stretches the wait by half, and one that brings anything goes
/// back to the shortest.
/// </summary>
internal static class PollPace
{
    /// <summary>The wait after a request.</summary>
    /// <param name="last">The wait before it.</param>
    /// <param name="broughtAnything">Whether it brought anything.</param>
    /// <param name="named">The time YouTube names, or zero.</param>
    /// <param name="options">The shortest and longest wait.</param>
    /// <returns>The wait.</returns>
    public static TimeSpan Next(
        TimeSpan last,
        bool broughtAnything,
        TimeSpan named,
        YTLiveChatOptions options
    )
    {
        TimeSpan shortest = options.RequestInterval;
        if (broughtAnything)
        {
            return shortest;
        }

        TimeSpan longest = options.IdleRequestInterval;
        if (named > TimeSpan.Zero && named < longest)
        {
            longest = named;
        }

        TimeSpan stretched = last * 1.5;
        stretched = stretched < longest ? stretched : longest;
        return stretched > shortest ? stretched : shortest;
    }
}
