using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;

namespace YTLiveChat.Tests.TestData;

/// <summary>
/// Answers the client's requests like YouTube. An address is the path without the language, such as
/// <c>watch?v=VIDEO</c>, <c>@channel/live</c> or <c>player</c>; a chat request is also known by its token,
/// <c>get_live_chat#TOKEN</c>.
/// </summary>
internal sealed class FakeYouTube : HttpMessageHandler
{
    private readonly ConcurrentDictionary<string, Queue<object>> _answers = new(
        StringComparer.Ordinal
    );

    /// <summary>Gets the addresses asked for, in their order.</summary>
    public ConcurrentQueue<string> Requests { get; } = new();

    /// <summary>Gets the bodies sent to the API, in their order.</summary>
    public ConcurrentQueue<JsonElement> Bodies { get; } = new();

    public ConcurrentQueue<HttpRequestMessage> Messages { get; } = new();

    /// <summary>
    /// Sets what an address answers: a text, a status or an error to throw. The last one is repeated.
    /// </summary>
    public FakeYouTube Answer(string address, params object[] answers)
    {
        _answers[address] = new Queue<object>(answers);
        return this;
    }

    public int Count(string address) => Requests.Count(request => request == address);

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        Messages.Enqueue(request);
        string address = AddressOf(
            request.RequestUri ?? throw new InvalidOperationException("No address.")
        );
        if (request.Content is { } content)
        {
            using var body = JsonDocument.Parse(
                await content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false)
            );
            Bodies.Enqueue(body.RootElement.Clone());
            if (body.RootElement.TryGetProperty("continuation", out JsonElement token))
            {
                string named = $"{address}#{token.GetString()}";
                address = _answers.ContainsKey(named) ? named : address;
            }
        }

        Requests.Enqueue(address);
        object answer = HttpStatusCode.NotFound;
        if (_answers.TryGetValue(address, out Queue<object>? answers))
        {
            lock (answers)
            {
                answer = answers.Count > 1 ? answers.Dequeue() : answers.Peek();
            }
        }

        return answer switch
        {
            Exception exception => throw exception,
            HttpStatusCode status => new HttpResponseMessage(status),
            string text => new HttpResponseMessage
            {
                Content = new StringContent(text, Encoding.UTF8),
            },
            _ => throw new InvalidOperationException($"{address} answers with {answer}."),
        };
    }

    private static string AddressOf(Uri uri)
    {
        string path = Uri.UnescapeDataString(uri.AbsolutePath).TrimStart('/');
        string? video = uri
            .Query.TrimStart('?')
            .Split('&')
            .FirstOrDefault(static part => part.StartsWith("v=", StringComparison.Ordinal));
        if (video is not null)
        {
            return $"{path}?{video}";
        }

        return path.StartsWith("youtubei/", StringComparison.Ordinal) ? path.Split('/')[^1] : path;
    }
}
