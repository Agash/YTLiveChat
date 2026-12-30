using System.Diagnostics.CodeAnalysis;

namespace YTLiveChat.Tools.Commands;

/// <summary>Saves pages as the library is served them, as data for tests.</summary>
[SuppressMessage("Usage", "MA0076", Justification = "The program runs with the invariant culture.")]
internal static class PageCommand
{
    public static async Task<int> RunAsync(Arguments arguments, CancellationToken cancellationToken)
    {
        string folder = arguments.Option("out") ?? "pages";
        _ = Directory.CreateDirectory(folder);
        using PageKeeper keeper = new();
        using HttpClient http = new(keeper);
        await using YTLiveChatClient client = new(httpClient: http);
        foreach (LiveChatSource source in arguments.Sources())
        {
            await SaveAsync(source, "watch", () =>
                    client.GetStreamDetailsAsync(source, cancellationToken)
                )
                .ConfigureAwait(false);
            if (source.IsChannel)
            {
                await SaveAsync(source, "channel", () =>
                        client.GetChannelInfoAsync(source, cancellationToken)
                    )
                    .ConfigureAwait(false);
                await SaveAsync(source, "streams", () =>
                        client.GetStreamsAsync(source, cancellationToken)
                    )
                    .ConfigureAwait(false);
            }
        }

        return 0;

        async Task SaveAsync(LiveChatSource source, string kind, Func<Task> read)
        {
            try
            {
                await read().ConfigureAwait(false);
            }
            catch (LiveChatException exception)
            {
                Console.WriteLine($"{source} {kind}: {exception.Failure}");
            }

            string name = $"{source}.{kind}.{TimeProvider.System.GetUtcNow():yyyy-MM-dd}.html";
            await File.WriteAllBytesAsync(
                    Path.Combine(folder, name),
                    keeper.Last,
                    cancellationToken
                )
                .ConfigureAwait(false);
            Console.WriteLine($"{name}: {keeper.Last.Length:N0} bytes");
        }
    }
}
