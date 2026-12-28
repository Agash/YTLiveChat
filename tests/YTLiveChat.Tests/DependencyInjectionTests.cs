using Microsoft.Extensions.DependencyInjection;
using YTLiveChat.DependencyInjection;
using YTLiveChat.Tests.TestData;

namespace YTLiveChat.Tests;

[TestClass]
public sealed class DependencyInjectionTests
{
    public required TestContext TestContext { get; init; }

    [TestMethod]
    public async Task AddYTLiveChatClient_GivesEachConsumerItsOwnClientWithTheOptions()
    {
        using FakeYouTube youTube = new();
        _ = youTube.Answer("@channel/streams", Pages.Streams(("live", StreamStatus.Live)));
        ServiceCollection services = new();
        _ = services
            .AddYTLiveChatClient(static options =>
                options.BaseAddress = new Uri("https://youtube.test")
            )
            .ConfigurePrimaryHttpMessageHandler(() => youTube);
        await using ServiceProvider provider = services.BuildServiceProvider();

        IYTLiveChatClient client = provider.GetRequiredService<IYTLiveChatClient>();
        IReadOnlyList<StreamInfo> streams = await client.GetStreamsAsync(
            ClientRig.Source,
            TestContext.CancellationToken
        );

        Assert.HasCount(1, streams);
        Uri? address = youTube.Messages.Single().RequestUri;
        Assert.IsNotNull(address);
        Assert.AreEqual("youtube.test", address.Host);
        Assert.AreNotSame(client, provider.GetRequiredService<IYTLiveChatClient>());
    }
}
