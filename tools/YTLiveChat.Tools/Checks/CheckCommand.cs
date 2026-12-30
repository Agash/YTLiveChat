using System.Diagnostics.CodeAnalysis;
using YTLiveChat.Tools.Commands;

namespace YTLiveChat.Tools.Checks;

/// <summary>
/// Checks the whole library against YouTube as it is now. First come the parts, one after another; then many chats are
/// read at once for some minutes and every kind of event is counted. The streams are looked for on the channels of a
/// list, as almost none lasts. The tables are Markdown, and the exit code is the number of failures. A kind that nobody
/// happened to send is reported and is no failure. <c>--only</c> runs the parts with a text in their name and nothing else.
/// </summary>
[SuppressMessage("Usage", "MA0076", Justification = "The program runs with the invariant culture.")]
internal static class CheckCommand
{
    // The slowest check reads two minutes.
    private static readonly TimeSpan _longest = TimeSpan.FromMinutes(4);

    public static async Task<int> RunAsync(Arguments arguments, CancellationToken cancellationToken)
    {
        await using YTLiveChatClient client = new();
        Channels channels = new(arguments.Sources("vtubers"));
        IEnumerable<Check> checks =
        [
            .. new PageChecks(client, channels).All,
            .. new ChatChecks(channels).All,
            .. new ReplayChecks(client).All,
        ];
        string? only = arguments.Option("only");
        if (only is not null)
        {
            checks = checks.Where(c => c.Name.Contains(only, StringComparison.OrdinalIgnoreCase));
        }

        int failed = 0;
        Console.WriteLine("| Check | Result | Seconds | Seen |\n|---|---|---|---|");
        foreach (Check check in checks)
        {
            if (await IsLimitedAsync(client, cancellationToken).ConfigureAwait(false))
            {
                Console.WriteLine(
                    "\nStopped: YouTube limits this address (429), so the rest would tell nothing about the library."
                );
                return failed + 1;
            }

            failed += await RunAsync(check, cancellationToken).ConfigureAwait(false) ? 0 : 1;
        }

        return only is not null
            ? failed
            : failed
                + await HarvestAsync(arguments, client, channels, cancellationToken)
                    .ConfigureAwait(false);
    }

    // A small page; the limit counts for all of them.
    private static async Task<bool> IsLimitedAsync(
        YTLiveChatClient client,
        CancellationToken cancellationToken
    )
    {
        try
        {
            _ = await client
                .GetStreamDetailsAsync(
                    LiveChatSource.FromVideoId(Samples.Missing),
                    cancellationToken
                )
                .ConfigureAwait(false);
        }
        catch (LiveChatException)
        {
            // There is no such video, which is an answer.
        }
        catch (RateLimitedException)
        {
            return true;
        }

        return false;
    }

    private static async Task<bool> RunAsync(Check check, CancellationToken cancellationToken)
    {
        long start = TimeProvider.System.GetTimestamp();
        bool passed = true;
        using CancellationTokenSource limit = new(_longest, TimeProvider.System);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            limit.Token
        );
        string seen;
        try
        {
            seen = await check.RunAsync(either.Token).ConfigureAwait(false);
        }
#pragma warning disable CA1031 // Whatever goes wrong is the check's result.
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
        {
            passed = false;
            seen =
                exception is CheckFailedException
                    ? exception.Message
                    : $"{exception.GetType().Name}: {exception.Message}";
        }

        string line = seen.Replace("|", "\\|", StringComparison.Ordinal).ReplaceLineEndings(" ");
        double seconds = TimeProvider.System.GetElapsedTime(start).TotalSeconds;
        Console.WriteLine(
            $"| {check.Name} | {(passed ? "passed" : "**FAILED**")} | {seconds:F1} | {line} |"
        );
        return passed;
    }

    private static async Task<int> HarvestAsync(
        Arguments arguments,
        YTLiveChatClient client,
        Channels channels,
        CancellationToken cancellationToken
    )
    {
        var time = TimeSpan.FromMinutes(arguments.Number("minutes", 5));
        Harvest harvest = new();
        IEnumerable<string> replays = channels
            .Streams.Where(static s =>
                s.Stream is { Status: StreamStatus.Past, ViewCount: not null }
            )
            .DistinctBy(static s => s.Channel)
            .Take(6)
            .Select(static s => s.Stream.VideoId);
        await Task.WhenAll(
                harvest.ReadLiveAsync(
                    channels,
                    time,
                    (int)arguments.Number("chats", 12),
                    cancellationToken
                ),
                harvest.ReadReplaysAsync(client, replays, 5000, cancellationToken)
            )
            .ConfigureAwait(false);
        int unknown = harvest.Print();
        Console.WriteLine(
            $"\n{harvest.Actions:N0} actions; {harvest.WentLive} scheduled streams went live meanwhile."
        );
        return unknown;
    }
}
