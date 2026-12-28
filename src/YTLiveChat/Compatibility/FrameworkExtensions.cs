#if !NET
namespace YTLiveChat.Compatibility;

/// <summary>Members .NET has and .NET Standard does not, under the names .NET gives them.</summary>
internal static class FrameworkExtensions
{
    extension(ArgumentNullException)
    {
        public static void ThrowIfNull(object? argument, string? paramName = null)
        {
            _ = argument ?? throw new ArgumentNullException(paramName);
        }
    }

    extension(Task)
    {
#pragma warning disable VSTHRD200 // The name .NET gives it.
        public static Task Delay(
            TimeSpan delay,
            TimeProvider timeProvider,
            CancellationToken cancellationToken
        ) => timeProvider.Delay(delay, cancellationToken);
#pragma warning restore VSTHRD200
    }

    extension(CancellationTokenSource source)
    {
        public Task CancelAsync() => Task.Run(source.Cancel);
    }

    extension(HttpContent content)
    {
        public Task<byte[]> ReadAsByteArrayAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return content.ReadAsByteArrayAsync();
        }
    }
}
#endif
