// Prints what a stream is and then its chat: YTLiveChat.Sample <@handle | channel id | video id | link> [--follow]
using System.Text;
using YTLiveChat;
using YTLiveChat.Sample;

Console.OutputEncoding = Encoding.UTF8;
if (args is not [var target, ..] || !LiveChatSource.TryParse(target, out LiveChatSource? source))
{
    Console.WriteLine("YTLiveChat.Sample <@handle | channel id | video id | link> [--follow]");
    return 1;
}

using CancellationTokenSource stop = new();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

// With FollowChannel the client waits for a channel's next stream when one ends.
await using YTLiveChatClient client = new(
    new YTLiveChatOptions { FollowChannel = args.Contains("--follow") }
);
try
{
    ChatPrinter.Print(await client.GetStreamDetailsAsync(source, stop.Token));
    return await ChatPrinter.RunAsync(client, source, stop.Token) ? 0 : 1;
}
catch (OperationCanceledException)
{
    return 0;
}
catch (Exception exception) when (exception is LiveChatException or HttpRequestException)
{
    Console.WriteLine(exception.Message);
    return 1;
}
