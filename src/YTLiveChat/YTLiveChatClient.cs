using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using YTLiveChat.Events;
using YTLiveChat.Internal;
using YTLiveChat.Reading;
using YTLiveChat.Wire;

namespace YTLiveChat;

/// <inheritdoc cref="IYTLiveChatClient"/>
public sealed class YTLiveChatClient : IYTLiveChatClient
{
    private readonly YTLiveChatOptions _options;
    private readonly HttpClient? _ownHttpClient;
    private readonly InnertubeClient _innertube;
    private readonly ILogger _logger;
    private readonly TimeProvider _time;
    private readonly Lock _gate = new();

    [SuppressMessage(
        "Usage",
        "CA2213:Disposable fields should be disposed",
        Justification = "It is cancelled; the session it stops still uses its token, and it holds no timer or handle."
    )]
    private CancellationTokenSource? _cancellation;
    private Task _running = Task.CompletedTask;
    private bool _isDisposed;

    /// <summary>Initializes a new instance of the <see cref="YTLiveChatClient"/> class.</summary>
    /// <param name="options">How to read; the defaults when null.</param>
    /// <param name="httpClient">
    /// Sends the requests. It stays the caller's; without one the client has its own.
    /// </param>
    /// <param name="logger">Receives the log.</param>
    /// <param name="timeProvider">The clock; the system's when null.</param>
    public YTLiveChatClient(
        YTLiveChatOptions? options = null,
        HttpClient? httpClient = null,
        ILogger<YTLiveChatClient>? logger = null,
        TimeProvider? timeProvider = null
    )
    {
        _options = options ?? new YTLiveChatOptions();
        HttpClient http = httpClient ?? CreateHttpClient();
        _ownHttpClient = httpClient is null ? http : null;
        _innertube = new InnertubeClient(http, _options.BaseAddress);
        _logger = logger ?? NullLogger<YTLiveChatClient>.Instance;
        _time = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc/>
    public event EventHandler<InitialPageLoadedEventArgs>? InitialPageLoaded;

    /// <inheritdoc/>
    public event EventHandler<ChatStoppedEventArgs>? ChatStopped;

    /// <inheritdoc/>
    public event EventHandler<ErrorOccurredEventArgs>? ErrorOccurred;

    /// <inheritdoc/>
    public event EventHandler<ChatRecoveredEventArgs>? ChatRecovered;

    /// <inheritdoc/>
    public event EventHandler<LivestreamStartedEventArgs>? LivestreamStarted;

    /// <inheritdoc/>
    public event EventHandler<LivestreamEndedEventArgs>? LivestreamEnded;

    /// <inheritdoc/>
    public event EventHandler<LivestreamInaccessibleEventArgs>? LivestreamInaccessible;

    /// <inheritdoc/>
    public event EventHandler<WaitingForLivestreamEventArgs>? WaitingForLivestream;

    /// <inheritdoc/>
    public event EventHandler<ChatReceivedEventArgs>? ChatReceived;

    /// <inheritdoc/>
    public event EventHandler<ChatItemDeletedEventArgs>? ChatItemDeleted;

    /// <inheritdoc/>
    public event EventHandler<ChatItemsDeletedByAuthorEventArgs>? ChatItemsDeletedByAuthor;

    /// <inheritdoc/>
    public event EventHandler<ChatItemReplacedEventArgs>? ChatItemReplaced;

    /// <inheritdoc/>
    public event EventHandler<GiftReceivedEventArgs>? GiftReceived;

    /// <inheritdoc/>
    public event EventHandler<GiftComboUpdatedEventArgs>? GiftComboUpdated;

    /// <inheritdoc/>
    public event EventHandler<PollUpdatedEventArgs>? PollUpdated;

    /// <inheritdoc/>
    public event EventHandler<PollClosedEventArgs>? PollClosed;

    /// <inheritdoc/>
    public event EventHandler<BannerAddedEventArgs>? BannerAdded;

    /// <inheritdoc/>
    public event EventHandler<BannerRemovedEventArgs>? BannerRemoved;

    /// <inheritdoc/>
    public event EventHandler<EngagementMessageReceivedEventArgs>? EngagementMessageReceived;

    /// <inheritdoc/>
    public event EventHandler<ChatModeChangedEventArgs>? ChatModeChanged;

    /// <inheritdoc/>
    public event EventHandler<CreatorGoalReceivedEventArgs>? CreatorGoalReceived;

    /// <inheritdoc/>
    public event EventHandler<ReactionsReceivedEventArgs>? ReactionsReceived;

    /// <inheritdoc/>
    public event EventHandler<ReplyCountReceivedEventArgs>? ReplyCountReceived;

    /// <inheritdoc/>
    public event EventHandler<StreamMetadataUpdatedEventArgs>? StreamMetadataUpdated;

    /// <inheritdoc/>
    public event EventHandler<RawActionReceivedEventArgs>? RawActionReceived;

    /// <inheritdoc/>
    public event EventHandler<EntityMutationReceivedEventArgs>? EntityMutationReceived;

    /// <inheritdoc/>
    public void Start(LiveChatSource source) => _ = Start(source, observe: null);

    /// <inheritdoc/>
    public void Stop()
    {
        lock (_gate)
        {
            Cancel(_cancellation);
        }
    }

    /// <inheritdoc/>
    public Task StopAsync()
    {
        lock (_gate)
        {
            Cancel(_cancellation);
            return _running;
        }
    }

    /// <inheritdoc/>
    public IAsyncEnumerable<ChatItem> StreamChatItemsAsync(
        LiveChatSource source,
        CancellationToken cancellationToken = default
    ) =>
        StreamAsync(
            source,
            static args => (args as ChatReceivedEventArgs)?.ChatItem,
            cancellationToken
        );

    /// <inheritdoc/>
    public IAsyncEnumerable<RawActionReceivedEventArgs> StreamRawActionsAsync(
        LiveChatSource source,
        CancellationToken cancellationToken = default
    ) => StreamAsync(source, static args => args as RawActionReceivedEventArgs, cancellationToken);

    /// <inheritdoc/>
    public IAsyncEnumerable<ReplayChatItem> StreamChatReplayAsync(
        string videoId,
        TimeSpan? from = null,
        CancellationToken cancellationToken = default
    ) =>
        new ChatReplayReader(_innertube, _options, _time).ReadAsync(
            videoId,
            from ?? TimeSpan.Zero,
            cancellationToken
        );

    /// <inheritdoc/>
    public async Task<StreamDetails?> GetStreamDetailsAsync(
        LiveChatSource source,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        byte[] page = await _innertube
            .GetWatchPageAsync(source, cancellationToken)
            .ConfigureAwait(false)
            ?? throw NotFound(source);
        return StreamDetailsReader.Read(page, source.VideoId);
    }

    /// <inheritdoc/>
    public async Task<StreamMetadataItem> GetStreamMetadataAsync(
        string videoId,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(videoId);
        MetadataResponse response = await _innertube
            .GetMetadataAsync(
                InnertubeSettings.WithoutPage,
                videoId,
                continuation: null,
                cancellationToken
            )
            .ConfigureAwait(false);
        return EntityReader.ReadMetadata(response, videoId);
    }

    /// <inheritdoc/>
    public async Task<ChannelInfo?> GetChannelInfoAsync(
        LiveChatSource channel,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(channel);
        byte[]? page = await _innertube
            .GetChannelPageAsync(channel, cancellationToken)
            .ConfigureAwait(false);
        return page is null ? null : ChannelPageReader.Read(page);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<StreamInfo>> GetStreamsAsync(
        LiveChatSource channel,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(channel);
        byte[] page = await _innertube
            .GetStreamsPageAsync(channel, cancellationToken)
            .ConfigureAwait(false)
            ?? throw NotFound(channel);
        return StreamsPageReader.Read(page);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        lock (_gate)
        {
            _isDisposed = true;
            Cancel(_cancellation);
        }

        _ownHttpClient?.Dispose();
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        lock (_gate)
        {
            _isDisposed = true;
        }

        await StopAsync().ConfigureAwait(false);
        _ownHttpClient?.Dispose();
    }

    internal static HttpClient CreateHttpClient() =>
        new(CreateHandler()) { Timeout = TimeSpan.FromSeconds(30) };

    internal static HttpMessageHandler CreateHandler() =>
        new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
            UseCookies = false,
        };

    private static LiveChatException NotFound(LiveChatSource source) =>
        source.VideoId is { } video
            ? new(LiveChatFailure.VideoUnavailable, $"There is no video '{video}'.", video)
            : new(LiveChatFailure.ChannelNotFound, $"There is no channel '{source}'.");

    // In the background: what waits for the token would otherwise go on in the caller's thread, event handlers included.
    private static void Cancel(CancellationTokenSource? cancellation) =>
        _ = cancellation?.CancelAsync();

    // A session that was started waits for the one before it, so their events never mix.
    private CancellationTokenSource Start(LiveChatSource source, Action<EventArgs>? observe)
    {
        ArgumentNullException.ThrowIfNull(source);
        CancellationTokenSource cancellation = new();
        ChatSession session = new(
            source,
            new SessionContext(
                _innertube,
                _options,
                args =>
                {
                    observe?.Invoke(args);
                    Raise(args);
                },
                () => StreamMetadataUpdated is not null,
                _time,
                _logger
            )
        );
        lock (_gate)
        {
            if (_isDisposed)
            {
                cancellation.Dispose();
                throw new ObjectDisposedException(nameof(YTLiveChatClient));
            }

            Cancel(_cancellation);
            _cancellation = cancellation;
            Task previous = _running;
            _running = Task.Run(
                async () =>
                {
                    await previous.ConfigureAwait(false);
                    await session.RunAsync(cancellation.Token).ConfigureAwait(false);
                },
                CancellationToken.None
            );
        }

        return cancellation;
    }

    private async IAsyncEnumerable<T> StreamAsync<T>(
        LiveChatSource source,
        Func<EventArgs, T?> select,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
        where T : class
    {
        var items = Channel.CreateUnbounded<T>(new() { SingleReader = true, SingleWriter = true });
        CancellationTokenSource session = Start(source, args =>
        {
            if (select(args) is { } item)
            {
                _ = items.Writer.TryWrite(item);
            }
            else if (args is ChatStoppedEventArgs stopped)
            {
                _ = items.Writer.TryComplete(stopped.Error);
            }
        });
        try
        {
            await foreach (
                T item in items.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false)
            )
            {
                yield return item;
            }
        }
        finally
        {
            Cancel(session);
        }
    }

    // Every event has arguments of its own type, which tells them apart.
    [SuppressMessage(
        "Maintainability",
        "CA1502:Avoid excessive complexity",
        Justification = "One line for each event."
    )]
    private void Raise(EventArgs args)
    {
        try
        {
            switch (args)
            {
                case ChatReceivedEventArgs e:
                    ChatReceived?.Invoke(this, e);
                    break;
                case RawActionReceivedEventArgs e:
                    RawActionReceived?.Invoke(this, e);
                    break;
                case EntityMutationReceivedEventArgs e:
                    EntityMutationReceived?.Invoke(this, e);
                    break;
                case InitialPageLoadedEventArgs e:
                    InitialPageLoaded?.Invoke(this, e);
                    break;
                case ChatStoppedEventArgs e:
                    ChatStopped?.Invoke(this, e);
                    break;
                case ErrorOccurredEventArgs e:
                    ErrorOccurred?.Invoke(this, e);
                    break;
                case ChatRecoveredEventArgs e:
                    ChatRecovered?.Invoke(this, e);
                    break;
                case LivestreamStartedEventArgs e:
                    LivestreamStarted?.Invoke(this, e);
                    break;
                case LivestreamEndedEventArgs e:
                    LivestreamEnded?.Invoke(this, e);
                    break;
                case LivestreamInaccessibleEventArgs e:
                    LivestreamInaccessible?.Invoke(this, e);
                    break;
                case WaitingForLivestreamEventArgs e:
                    WaitingForLivestream?.Invoke(this, e);
                    break;
                case ChatItemDeletedEventArgs e:
                    ChatItemDeleted?.Invoke(this, e);
                    break;
                case ChatItemsDeletedByAuthorEventArgs e:
                    ChatItemsDeletedByAuthor?.Invoke(this, e);
                    break;
                case ChatItemReplacedEventArgs e:
                    ChatItemReplaced?.Invoke(this, e);
                    break;
                case GiftReceivedEventArgs e:
                    GiftReceived?.Invoke(this, e);
                    break;
                case GiftComboUpdatedEventArgs e:
                    GiftComboUpdated?.Invoke(this, e);
                    break;
                case PollUpdatedEventArgs e:
                    PollUpdated?.Invoke(this, e);
                    break;
                case PollClosedEventArgs e:
                    PollClosed?.Invoke(this, e);
                    break;
                case BannerAddedEventArgs e:
                    BannerAdded?.Invoke(this, e);
                    break;
                case BannerRemovedEventArgs e:
                    BannerRemoved?.Invoke(this, e);
                    break;
                case EngagementMessageReceivedEventArgs e:
                    EngagementMessageReceived?.Invoke(this, e);
                    break;
                case ChatModeChangedEventArgs e:
                    ChatModeChanged?.Invoke(this, e);
                    break;
                case CreatorGoalReceivedEventArgs e:
                    CreatorGoalReceived?.Invoke(this, e);
                    break;
                case ReactionsReceivedEventArgs e:
                    ReactionsReceived?.Invoke(this, e);
                    break;
                case ReplyCountReceivedEventArgs e:
                    ReplyCountReceived?.Invoke(this, e);
                    break;
                case StreamMetadataUpdatedEventArgs e:
                    StreamMetadataUpdated?.Invoke(this, e);
                    break;
                default:
                    throw new InvalidOperationException($"No event takes {args.GetType()}.");
            }
        }
#pragma warning disable CA1031 // A handler's mistake must not end the chat for everyone else.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            _logger.HandlerFailed(exception, args.GetType().Name);
        }
    }
}
