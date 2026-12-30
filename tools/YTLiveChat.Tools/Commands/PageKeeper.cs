using System.Diagnostics.CodeAnalysis;

namespace YTLiveChat.Tools.Commands;

/// <summary>Keeps the last answer.</summary>
[SuppressMessage(
    "Reliability",
    "CA2000",
    Justification = "DelegatingHandler disposes the handler it is given."
)]
internal sealed class PageKeeper() : DelegatingHandler(YTLiveChatClient.CreateHandler())
{
    public byte[] Last { get; private set; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        HttpResponseMessage response = await base.SendAsync(request, cancellationToken)
            .ConfigureAwait(false);
        await response.Content.LoadIntoBufferAsync(cancellationToken).ConfigureAwait(false);
        Last = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        return response;
    }
}
