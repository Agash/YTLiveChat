using YTLiveChat.Tools.Commands;

namespace YTLiveChat.Tools.Checks;

/// <summary>
/// Checks the whole library against YouTube as it is now. First come the parts, one after another; then many chats are
/// read at once for some minutes and every kind of event is counted. The streams are looked for on the channels of a
/// list, as almost none lasts. The tables are Markdown, and the exit code is the number of failures. A kind that nobody
/// happened to send is reported and is no failure.
/// </summary>
internal static class CheckCommand
{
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
        int failed = 0;
        Console.WriteLine("| Check | Result | Seconds | Seen |\n|---|---|---|---|");
        foreach (Check check in checks)
        {
            failed += await RunAsync(check, cancellationToken).ConfigureAwait(false) ? 0 : 1;
        }

        return failed
            + await HarvestAsync(arguments, client, channels, cancellationToken)
                .ConfigureAwait(false);
    }

    private static async Task<bool> RunAsync(Check check, CancellationToken cancellationToken)
    {
        long start = TimeProvider.System.GetTimestamp();
        bool passed = true;
        string seen;
        try
        {
            seen = await check.RunAsync(cancellationToken).ConfigureAwait(false);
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
