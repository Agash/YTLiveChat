using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.Extensions.Logging;

namespace YTLiveChat.Tools.Commands;

/// <summary>
/// Reads chats for a while, saves every answer of YouTube's API for <c>gaps</c>, and prints what happens to the
/// streams.
/// </summary>
[SuppressMessage("Usage", "MA0076", Justification = "The program runs with the invariant culture.")]
internal static class RecordCommand
{
    public static async Task<int> RunAsync(Arguments arguments, CancellationToken cancellationToken)
    {
        string folder = arguments.Option("out") ?? "recordings";
        _ = Directory.CreateDirectory(folder);
        using ILoggerFactory logs = LoggerFactory.Create(static builder =>
            builder
                .SetMinimumLevel(LogLevel.Warning)
                .AddSimpleConsole(static o => o.SingleLine = true)
        );
        using CancellationTokenSource time = new(
            TimeSpan.FromMinutes(arguments.Number("minutes", 60)),
            TimeProvider.System
        );
        using var end = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            time.Token
        );
        await Task.WhenAll(
                arguments.Sources().Select(source => RecordAsync(source, folder, logs, end.Token))
            )
            .ConfigureAwait(false);
        return 0;
    }

    private static async Task RecordAsync(
        LiveChatSource source,
        string folder,
        ILoggerFactory logs,
        CancellationToken cancellationToken
    )
    {
        string started = TimeProvider
            .System.GetUtcNow()
            .ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        await using AnswerRecorder recorder = new(
            Path.Combine(folder, $"{source}.{started}.jsonl")
        );
        using HttpClient http = new(recorder);
        await using YTLiveChatClient client = new(
            new YTLiveChatOptions { FollowChannel = source.IsChannel },
            http,
            logs.CreateLogger<YTLiveChatClient>()
        );
        int messages = 0;
        TaskCompletionSource stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
        client.ChatReceived += (_, _) => messages++;
        client.InitialPageLoaded += (_, e) => Say($"found {e.VideoId}");
        client.LivestreamStarted += (_, e) => Say($"live {e.VideoId}");
        client.LivestreamEnded += (_, e) => Say($"ended {e.VideoId}: {e.Reason}");
        client.WaitingForLivestream += (_, _) => Say("waiting for a stream");
        client.LivestreamInaccessible += (_, e) => Say($"no access to {e.VideoId}: {e.Failure}");
        client.ErrorOccurred += (_, e) => Say($"error: {e.Error.Message}");
        client.ChatRecovered += (_, _) => Say("recovered");
        client.StreamMetadataUpdated += (_, _) => { };
        client.ChatStopped += (_, e) =>
        {
            Say($"stopped: {e.Reason} {e.Error?.Message}");
            _ = stopped.TrySetResult();
        };
        await using (cancellationToken.Register(client.Stop).ConfigureAwait(false))
        {
            client.Start(source);
            await stopped.Task.ConfigureAwait(false);
        }

        void Say(string what) =>
            Console.WriteLine(
                $"{TimeProvider.System.GetUtcNow():HH:mm:ss} {source, -28} {messages, 6} messages  {what}"
            );
    }
}
