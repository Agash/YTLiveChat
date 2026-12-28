namespace YTLiveChat.Tools.Commands;

/// <summary>One of the tool's commands.</summary>
/// <param name="Name">What it is called by.</param>
/// <param name="Usage">Its arguments and what it does, for the overview.</param>
/// <param name="RunAsync">Runs it and gives the exit code.</param>
internal sealed record Command(
    string Name,
    string Usage,
    Func<Arguments, CancellationToken, Task<int>> RunAsync
);
