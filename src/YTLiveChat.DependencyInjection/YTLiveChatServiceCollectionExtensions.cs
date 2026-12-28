using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace YTLiveChat.DependencyInjection;

/// <summary>Registers the YouTube live chat client.</summary>
public static class YTLiveChatServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IYTLiveChatClient"/>. Every request for one gives a new client, as each reads one chat; its
    /// connections come from <see cref="IHttpClientFactory"/>.
    /// </summary>
    /// <param name="services">The services to add it to.</param>
    /// <param name="configure">Changes the options.</param>
    /// <returns>Configures how the clients send their requests, for example through a proxy.</returns>
    public static IHttpClientBuilder AddYTLiveChatClient(
        this IServiceCollection services,
        Action<YTLiveChatOptions>? configure = null
    )
    {
        ArgumentNullException.ThrowIfNull(services);
        OptionsBuilder<YTLiveChatOptions> options = services.AddOptions<YTLiveChatOptions>();
        if (configure is not null)
        {
            _ = options.Configure(configure);
        }

        services.TryAddTransient<IYTLiveChatClient>(static provider => new YTLiveChatClient(
            provider.GetRequiredService<IOptions<YTLiveChatOptions>>().Value,
            provider
                .GetRequiredService<IHttpClientFactory>()
                .CreateClient(nameof(YTLiveChatClient)),
            provider.GetService<ILogger<YTLiveChatClient>>(),
            provider.GetService<TimeProvider>()
        ));
        return services
            .AddHttpClient(nameof(YTLiveChatClient), static http =>
                http.Timeout = TimeSpan.FromSeconds(30)
            )
            .ConfigurePrimaryHttpMessageHandler(YTLiveChatClient.CreateHandler);
    }
}
