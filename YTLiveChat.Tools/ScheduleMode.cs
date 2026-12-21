using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.Extensions.Logging.Abstractions;
using YTLiveChat.Contracts;
using YTLiveChat.Contracts.Models;
using YTLiveChat.Services;

/// <summary>
/// Schedule mode: reads the streams tab of many channels at once and lists what is live now and what is scheduled to
/// start soon, soonest first. Only the streams tab is fetched per channel, so a long list is quick; a channel that
/// fails (a wrong handle, a removed channel) is reported and skipped.
/// </summary>
internal static class ScheduleMode
{
    public static async Task<int> RunAsync(string[] args)
    {
        List<string> targets = [];
        TimeSpan within = TimeSpan.FromHours(12);
        int parallel = 6;
        foreach (string arg in args)
        {
            if (arg.StartsWith("--targets-file=", StringComparison.Ordinal))
            {
                targets.AddRange(
                    File.ReadAllLines(arg["--targets-file=".Length..])
                        .Select(static line => line.Split('#')[0].Trim())
                        .Where(static line => line.Length > 0)
                );
            }
            else if (arg.StartsWith("--within=", StringComparison.Ordinal))
            {
                within = TimeSpan.FromHours(
                    double.Parse(arg["--within=".Length..], CultureInfo.InvariantCulture)
                );
            }
            else if (arg.StartsWith("--parallel=", StringComparison.Ordinal))
            {
                parallel = int.Parse(arg["--parallel=".Length..], CultureInfo.InvariantCulture);
            }
            else
            {
                targets.Add(arg);
            }
        }

        targets = [.. targets.Distinct(StringComparer.OrdinalIgnoreCase)];
        if (targets.Count == 0)
        {
            Console.WriteLine(
                "Usage: schedule [--within=<hours>] [--parallel=<n>] [--targets-file=<path>] <@handle | UCchannelId>...\n"
                    + "  Lists live streams and streams scheduled within the given hours (default 12), soonest first.\n"
                    + "  A targets file has one channel per line; '#' starts a comment."
            );
            return 1;
        }

        using HttpClient httpClient = new() { BaseAddress = new Uri("https://www.youtube.com") };
        YTHttpClient ytHttpClient = new(httpClient, NullLogger<YTHttpClient>.Instance);
        using YTLiveChat.Services.YTLiveChat liveChat = new(new YTLiveChatOptions(), ytHttpClient);

        ConcurrentBag<(string Channel, StreamInfo Stream)> found = [];
        ConcurrentBag<(string Channel, string Error)> failed = [];
        DateTimeOffset now = DateTimeOffset.UtcNow;
        await Parallel
            .ForEachAsync(
                targets,
                new ParallelOptions { MaxDegreeOfParallelism = parallel },
                async (target, ct) =>
                {
                    try
                    {
                        bool isHandle = !target.StartsWith("UC", StringComparison.Ordinal);
                        IReadOnlyList<StreamInfo> streams = await liveChat
                            .GetStreamsAsync(
                                handle: isHandle ? target : null,
                                channelId: isHandle ? null : target,
                                cancellationToken: ct
                            )
                            .ConfigureAwait(false);
                        foreach (StreamInfo stream in streams)
                        {
                            bool soon =
                                stream.Status == StreamStatus.Upcoming
                                && stream.ScheduledAt is { } at
                                && at - now <= within
                                && at - now >= -within;
                            if (stream.Status == StreamStatus.Live || soon)
                            {
                                found.Add((target, stream));
                            }
                        }
                    }
                    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
                    {
                        failed.Add((target, ex.Message));
                    }
                }
            )
            .ConfigureAwait(false);

        Console.WriteLine($"Scanned {targets.Count} channels at {now:yyyy-MM-dd HH:mm} UTC.");
        foreach (
            (string channel, StreamInfo stream) in found
                .OrderBy(static f => f.Stream.Status == StreamStatus.Live ? 0 : 1)
                .ThenBy(static f => f.Stream.ScheduledAt)
        )
        {
            string when =
                stream.Status == StreamStatus.Live
                    ? $"LIVE now ({stream.ViewerCount?.ToString(CultureInfo.InvariantCulture) ?? "?"} watching)"
                    : $"{stream.ScheduledAt:yyyy-MM-dd HH:mm} UTC (in {Until(stream.ScheduledAt!.Value - now)})";
            Console.WriteLine($"{when, -40} {channel, -24} {stream.LiveId}  {stream.Title}");
        }

        foreach ((string channel, string error) in failed.OrderBy(static f => f.Channel))
        {
            Console.WriteLine($"FAILED {channel}: {error}");
        }

        return 0;
    }

    private static string Until(TimeSpan span) =>
        span < TimeSpan.Zero ? "overdue " + Until(-span)
        : span.TotalHours >= 1 ? $"{(int)span.TotalHours}h {span.Minutes:00}m"
        : $"{span.Minutes}m";
}
