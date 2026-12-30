using System.Diagnostics.CodeAnalysis;

namespace YTLiveChat.Tools.Checks;

/// <summary>Lets some of the requests for the chat fail, as a lost connection does.</summary>
/// <param name="failFrom">The first request that fails, counted from one.</param>
/// <param name="failTo">The last request that fails.</param>
[SuppressMessage(
    "Reliability",
    "CA2000",
    Justification = "DelegatingHandler disposes the handler it is given."
)]
internal sealed class FailingHandler(int failFrom, int failTo)
    : DelegatingHandler(YTLiveChatClient.CreateHandler())
{
    private int _requests;

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    ) =>
        request.RequestUri is { } address
        && address.AbsolutePath.EndsWith("/get_live_chat", StringComparison.Ordinal)
        && Interlocked.Increment(ref _requests) is var number
        && number >= failFrom
        && number <= failTo
            ? throw new HttpRequestException("No connection (made up by the check).")
            : base.SendAsync(request, cancellationToken);
}
