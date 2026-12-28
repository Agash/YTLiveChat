using YTLiveChat.Tests.TestData;

namespace YTLiveChat.Tests;

/// <summary>A client on a fake YouTube with a fast clock, and what it raised.</summary>
internal sealed class ClientRig : IAsyncDisposable
{
    public const string Channel = "@channel";
    public const string Chat = "get_live_chat";
    private readonly HttpClient _http;

    public ClientRig(TestContext context, YTLiveChatOptions? options = null)
    {
        _http = new HttpClient(YouTube);
        Client = new YTLiveChatClient(
            options,
            _http,
            new TestContextLogger(context),
            new FastClock(speed: 200)
        );
        Events = new EventRecorder(Client);
    }

    public static LiveChatSource Source { get; } = LiveChatSource.FromHandle(Channel);

    public FakeYouTube YouTube { get; } = new();

    public YTLiveChatClient Client { get; }

    public EventRecorder Events { get; }

    public async ValueTask DisposeAsync()
    {
        await Client.DisposeAsync().ConfigureAwait(false);
        _http.Dispose();
    }
}
