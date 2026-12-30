using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace YTLiveChat.Tools.Commands;

/// <summary>Writes every answer of YouTube's API to a file, one per line: the endpoint, a tab and the JSON.</summary>
[SuppressMessage(
    "Reliability",
    "CA2000",
    Justification = "DelegatingHandler disposes the handler it is given."
)]
internal sealed class AnswerRecorder(string path)
    : DelegatingHandler(YTLiveChatClient.CreateHandler()),
        IAsyncDisposable
{
    private readonly StreamWriter _file = new(
        path,
        append: true,
        new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)
    );
    private readonly SemaphoreSlim _gate = new(1);

    public async ValueTask DisposeAsync()
    {
        await _file.DisposeAsync().ConfigureAwait(false);
        _gate.Dispose();
        Dispose(disposing: true);
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        HttpResponseMessage response = await base.SendAsync(request, cancellationToken)
            .ConfigureAwait(false);
        string address = request.RequestUri?.AbsolutePath ?? string.Empty;
        if (
            !response.IsSuccessStatusCode
            || !address.StartsWith("/youtubei/", StringComparison.Ordinal)
        )
        {
            return response;
        }

        await response.Content.LoadIntoBufferAsync(cancellationToken).ConfigureAwait(false);
        string json = await response
            .Content.ReadAsStringAsync(cancellationToken)
            .ConfigureAwait(false);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await _file
                .WriteLineAsync(
                    $"{Path.GetFileName(address)}\t{json.ReplaceLineEndings(string.Empty)}"
                )
                .ConfigureAwait(false);
        }
        finally
        {
            _ = _gate.Release();
        }

        return response;
    }
}
