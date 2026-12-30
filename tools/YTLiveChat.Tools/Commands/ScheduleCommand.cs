using System.Diagnostics.CodeAnalysis;

namespace YTLiveChat.Tools.Commands;

/// <summary>Lists what is live on many channels and what starts soon.</summary>
[SuppressMessage("Usage", "MA0076", Justification = "The program runs with the invariant culture.")]
internal static class ScheduleCommand
{
    public static async Task<int> RunAsync(Arguments arguments, CancellationToken cancellationToken)
    {
        var ahead = TimeSpan.FromHours(arguments.Number("hours", 12));
        DateTimeOffset now = TimeProvider.System.GetUtcNow();
        IReadOnlyList<ChannelStream> streams = await ReadAsync(
                arguments.Sources("vtubers"),
                cancellationToken
            )
            .ConfigureAwait(false);
        foreach (
            ChannelStream live in streams.Where(static s => s.Stream.Status == StreamStatus.Live)
        )
        {
            Console.WriteLine(
                $"LIVE   {live.Stream.ViewerCount, 8:N0}  {live.Stream.VideoId}  {live}"
            );
        }

        foreach (
            ChannelStream soon in streams
                .Where(s =>
                    s.Stream.ScheduledAt > now.AddMinutes(-30) && s.Stream.ScheduledAt < now + ahead
                )
                .OrderBy(static s => s.Stream.ScheduledAt)
        )
        {
            Console.WriteLine(
                $"{soon.Stream.ScheduledAt:MM-dd HH:mm} UTC  {soon.Stream.VideoId}  {soon}"
            );
        }

        return 0;
    }

    /// <summary>The streams tabs of channels, the live ones with the most viewers first.</summary>
    public static async Task<IReadOnlyList<ChannelStream>> ReadAsync(
        IEnumerable<LiveChatSource> channels,
        CancellationToken cancellationToken
    )
    {
        await using YTLiveChatClient client = new();
        List<ChannelStream> streams = [];
        await Parallel
            .ForEachAsync(
                channels,
                new ParallelOptions
                {
                    MaxDegreeOfParallelism = 6,
                    CancellationToken = cancellationToken,
                },
                async (channel, token) =>
                {
                    try
                    {
                        IReadOnlyList<StreamInfo> tab = await client
                            .GetStreamsAsync(channel, token)
                            .ConfigureAwait(false);
                        lock (streams)
                        {
                            streams.AddRange(
                                tab.Select(stream => new ChannelStream(channel, stream))
                            );
                        }
                    }
                    catch (Exception exception)
                        when (exception is LiveChatException or HttpRequestException)
                    {
                        Console.WriteLine($"{channel}: {exception.Message}");
                    }
                }
            )
            .ConfigureAwait(false);
        return [.. streams.OrderByDescending(static s => s.Stream.ViewerCount ?? 0)];
    }
}
