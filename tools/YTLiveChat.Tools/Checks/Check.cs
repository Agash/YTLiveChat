namespace YTLiveChat.Tools.Checks;

/// <summary>One thing the library must do with YouTube as it is now.</summary>
/// <param name="Name">What is checked.</param>
/// <param name="RunAsync">Does it and tells what it saw; throws a <see cref="CheckFailedException"/> when it is wrong.</param>
internal sealed record Check(string Name, Func<CancellationToken, Task<string>> RunAsync);
