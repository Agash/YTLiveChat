using System.Text;
using YTLiveChat.Tools.Checks;
using YTLiveChat.Tools.Commands;

Console.OutputEncoding = Encoding.UTF8;
Command[] commands =
[
    new(
        "check",
        "[--only TEXT] [--list FILE] [--minutes 5] [--chats 12]  checks the library against YouTube as it is now",
        CheckCommand.RunAsync
    ),
    new(
        "schedule",
        "[CHANNEL...] [--list FILE] [--hours 12]   what is live and what starts soon",
        ScheduleCommand.RunAsync
    ),
    new(
        "record",
        "SOURCE... [--minutes 60] [--out DIR]     reads chats and saves every answer",
        RecordCommand.RunAsync
    ),
    new(
        "gaps",
        "FILE...                                what recorded answers have and the library leaves out",
        GapsCommand.RunAsync
    ),
    new(
        "page",
        "SOURCE... [--out DIR]                  saves pages as data for tests",
        PageCommand.RunAsync
    ),
];
if (commands.FirstOrDefault(c => c.Name == args.FirstOrDefault()) is not { } command)
{
    foreach (Command known in commands)
    {
        Console.WriteLine($"{known.Name} {known.Usage}");
    }

    return 1;
}

using CancellationTokenSource cancellation = new();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};
return await command.RunAsync(new Arguments(args.AsSpan(1)), cancellation.Token);
