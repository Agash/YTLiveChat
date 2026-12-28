using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Moq;
using YTLiveChat.Contracts;
using YTLiveChat.Contracts.Models;
using YTLiveChat.Contracts.Services;
using YTLiveChat.Models;
using YTLiveChat.Models.Response;
using YTLiveChat.Services;
using YTLiveChat.Tests.TestData;

namespace YTLiveChat.Tests.Services;

[TestClass]
public class YTLiveChatServiceTests
{
    private const int TestRequestFrequencyMilliseconds = 100;
    private const int DefaultTestTimeoutSeconds = 7;

    private Mock<YTHttpClient> _mockYtHttpClient = null!;
    private YTLiveChatOptions _ytLiveChatOptions = null!;
    private Mock<ILogger<YTLiveChat.Services.YTLiveChat>> _mockLogger = null!;
    private YTLiveChat.Services.YTLiveChat _service = null!;
    private CancellationTokenSource _testMethodCts = null!;

    public TestContext TestContext { get; set; } = null!;

    [TestInitialize]
    public void TestInitialize()
    {
        _testMethodCts = new CancellationTokenSource();
        _ytLiveChatOptions = new YTLiveChatOptions
        {
            RequestFrequency = TestRequestFrequencyMilliseconds,
            DebugLogReceivedJsonItems = false,
        };
        _mockLogger = new Mock<ILogger<YTLiveChat.Services.YTLiveChat>>();
        _mockYtHttpClient = new Mock<YTHttpClient>(
            Mock.Of<HttpClient>(),
            Mock.Of<ILogger<YTHttpClient>>()
        );
        _service = new YTLiveChat.Services.YTLiveChat(
            _ytLiveChatOptions,
            _mockYtHttpClient.Object,
            _mockLogger.Object
        );
        _mockLogger.Object.LogInformation(
            "TEST: TestInitialize completed for test: {TestName}",
            TestContext.TestName
        );
    }

    [TestCleanup]
    public async Task TestCleanup()
    {
        _mockLogger.Object.LogInformation(
            "TEST: TestCleanup started for test: {TestName}",
            TestContext.TestName
        );

        _testMethodCts.Cancel();
        _testMethodCts.Dispose();

        _service.Dispose();

        try
        {
            await Task.Delay(TestRequestFrequencyMilliseconds * 2, CancellationToken.None);
        }
        catch (TaskCanceledException)
        { /* Expected if test itself timed out */
        }

        _mockLogger.Object.LogInformation(
            "TEST: TestCleanup completed for test: {TestName}",
            TestContext.TestName
        );
    }

    private async Task<T> WaitForTcsResult<T>(TaskCompletionSource<T> tcs, string eventName)
    {
        try
        {
            return await tcs.Task.WaitAsync(
                TimeSpan.FromSeconds(DefaultTestTimeoutSeconds),
                _testMethodCts.Token
            );
        }
        catch (TimeoutException)
        {
            _mockLogger.Object.LogError(
                "[{TestName}] Timeout waiting for {EventName}.",
                TestContext.TestName,
                eventName
            );
            throw;
        }
        catch (OperationCanceledException) when (_testMethodCts.IsCancellationRequested)
        {
            _mockLogger.Object.LogWarning(
                "[{TestName}] Test method cancelled while waiting for {EventName}.",
                TestContext.TestName,
                eventName
            );
            throw;
        }
    }

    [TestMethod]
    public async Task Start_SuccessfulInitializationAndFirstPoll_EventsFired()
    {
        string liveId = "TstLive0001";
        string apiKey = "apiKey_InitAndPoll_01";
        string clientVersion = "clientV_InitAndPoll_01";
        string initialContinuationFromHtml = "initialCont_FromHtml_01";
        string nextContinuationAfterPoll = "nextCont_AfterPoll_01";

        _mockLogger.Object.LogInformation("[{TestName}] Setting up mocks.", TestContext.TestName);

        string pageHtml = UtilityTestData.GetSampleLivePageHtml(
            liveId,
            apiKey,
            clientVersion,
            initialContinuationFromHtml
        );

        string itemRendererContentJson = TextMessageTestData.SimpleTextMessage1();
        string itemObjectJson =
            $$"""{ "liveChatTextMessageRenderer": {{itemRendererContentJson}} }""";

        string responseJsonForFirstPoll = UtilityTestData.WrapItemsInLiveChatResponse(
            [itemObjectJson],
            nextContinuationAfterPoll
        );
        LiveChatResponse liveChatResponseForFirstPoll = UtilityTestData.ReadResponse(
            responseJsonForFirstPoll
        );
        Assert.IsNotNull(liveChatResponseForFirstPoll, "Deserialization of mock response failed.");

        _ = _mockYtHttpClient
            .Setup(client =>
                client.GetOptionsAsync(null, null, liveId, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(pageHtml);

        _ = _mockYtHttpClient
            .Setup(client =>
                client.GetLiveChatAsync(
                    It.Is<FetchOptions>(fo =>
                        fo.LiveId == liveId
                        && fo.ApiKey == apiKey
                        && fo.ClientVersion == clientVersion
                        && fo.Continuation == initialContinuationFromHtml
                    ),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((liveChatResponseForFirstPoll, responseJsonForFirstPoll));

        TaskCompletionSource<InitialPageLoadedEventArgs> initialPageLoadedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        TaskCompletionSource<ChatReceivedEventArgs> chatReceivedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );

        _service.InitialPageLoaded += (sender, eventArgs) =>
            initialPageLoadedTcs.TrySetResult(eventArgs);
        _service.ChatReceived += (sender, eventArgs) => chatReceivedTcs.TrySetResult(eventArgs);

        _service.Start(liveId: liveId);

        InitialPageLoadedEventArgs initialArgs = await WaitForTcsResult(
            initialPageLoadedTcs,
            "InitialPageLoaded"
        );
        Assert.IsNotNull(initialArgs);
        Assert.AreEqual(liveId, initialArgs.LiveId);

        ChatReceivedEventArgs receivedArgs = await WaitForTcsResult(
            chatReceivedTcs,
            "ChatReceived"
        );
        Assert.IsNotNull(receivedArgs);
        Assert.AreEqual("MSG_ID_SIMPLE_01", receivedArgs.ChatItem.Id);

        _mockYtHttpClient.Verify(
            client => client.GetOptionsAsync(null, null, liveId, It.IsAny<CancellationToken>()),
            Times.Once
        );
        _mockYtHttpClient.Verify(
            client =>
                client.GetLiveChatAsync(
                    It.Is<FetchOptions>(fo =>
                        fo.LiveId == liveId
                        && fo.ApiKey == apiKey
                        && fo.ClientVersion == clientVersion
                        && fo.Continuation == initialContinuationFromHtml
                    ),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once,
            "First GetLiveChatAsync call was not made with expected FetchOptions."
        );
    }

    [TestMethod]
    [DataRow("live.rUEyequT3ro.2026-11-17.json", DisplayName = "The player says it is live")]
    [DataRow("sign-in-check.4t4AQ15yj1M.2026-12-28.json", DisplayName = "The player is refused")]
    public async Task Start_WaitingRoomThatGoesLive_StartsWhenBroadcastingAndEnds(string livePlayer)
    {
        _ytLiveChatOptions.LiveCheckFrequency = 50;
        string liveId = "WaitRoom001";
        string continuation = "cont_waiting_01";
        string livePage = UtilityTestData.GetSampleLivePageHtml(liveId, "key", "cv", continuation);
        string waitingPage = WaitingRoomPage(livePage);

        _ = _mockYtHttpClient
            .Setup(c => c.GetOptionsAsync(null, null, liveId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(waitingPage);
        _ = _mockYtHttpClient
            .SetupSequence(c =>
                c.GetPlayerAsync(It.IsAny<FetchOptions>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(PlayerFixture("waiting.rUEyequT3ro.2026-11-17.json"))
            .ReturnsAsync(PlayerFixture(livePlayer));
        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetUpdatedMetadataAsync(
                    It.IsAny<FetchOptions>(),
                    null,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                File.ReadAllText(
                    Path.Combine(AppContext.BaseDirectory, "Metadata", "live.2026-11-17.json")
                )
            );

        bool started = false;
        string continuingJson = UtilityTestData.WrapItemsInLiveChatResponse([], continuation);
        LiveChatResponse continuing = UtilityTestData.ReadResponse(continuingJson);
        string endedJson = UtilityTestData.EmptyLiveChatResponse();
        LiveChatResponse ended = UtilityTestData.ReadResponse(endedJson);
        _ = _mockYtHttpClient
            .Setup(c => c.GetLiveChatAsync(It.IsAny<FetchOptions>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
                Volatile.Read(ref started) ? (ended, endedJson) : (continuing, continuingJson)
            );

        TaskCompletionSource<LivestreamStartedEventArgs> startedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        TaskCompletionSource<LivestreamEndedEventArgs> endedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        int playerChecksAtStart = -1;
        _service.LivestreamStarted += (_, e) =>
        {
            playerChecksAtStart = _mockYtHttpClient.Invocations.Count(i =>
                i.Method.Name == nameof(YTHttpClient.GetPlayerAsync)
            );
            Volatile.Write(ref started, true);
            _ = startedTcs.TrySetResult(e);
        };
        _service.LivestreamEnded += (_, e) => _ = endedTcs.TrySetResult(e);

        _service.Start(liveId: liveId);

        LivestreamStartedEventArgs startedArgs = await WaitForTcsResult(
            startedTcs,
            "LivestreamStarted"
        );
        LivestreamEndedEventArgs endedArgs = await WaitForTcsResult(endedTcs, "LivestreamEnded");

        Assert.AreEqual(liveId, startedArgs.LiveId);
        Assert.AreEqual(liveId, endedArgs.LiveId);
        Assert.AreEqual(
            2,
            playerChecksAtStart,
            "Started before the player reported the stream live."
        );
    }

    [TestMethod]
    public async Task Start_WaitingRoomThatCloses_RaisesNeitherStartNorEnd()
    {
        _ytLiveChatOptions.LiveCheckFrequency = 50;
        string liveId = "WaitRoom002";
        string continuation = "cont_waiting_02";
        string waitingPage = WaitingRoomPage(
            UtilityTestData.GetSampleLivePageHtml(liveId, "key", "cv", continuation)
        );
        _ = _mockYtHttpClient
            .Setup(c => c.GetOptionsAsync(null, null, liveId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(waitingPage);
        _ = _mockYtHttpClient
            .Setup(c => c.GetPlayerAsync(It.IsAny<FetchOptions>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(PlayerFixture("waiting.rUEyequT3ro.2026-11-17.json"));

        string continuingJson = UtilityTestData.WrapItemsInLiveChatResponse([], continuation);
        string endedJson = UtilityTestData.EmptyLiveChatResponse();
        _ = _mockYtHttpClient
            .SetupSequence(c =>
                c.GetLiveChatAsync(It.IsAny<FetchOptions>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync((UtilityTestData.ReadResponse(continuingJson), continuingJson))
            .ReturnsAsync((UtilityTestData.ReadResponse(continuingJson), continuingJson))
            .ReturnsAsync((UtilityTestData.ReadResponse(endedJson), endedJson));

        int lifecycleEvents = 0;
        TaskCompletionSource<ChatStoppedEventArgs> stoppedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _service.LivestreamStarted += (_, _) => Interlocked.Increment(ref lifecycleEvents);
        _service.LivestreamEnded += (_, _) => Interlocked.Increment(ref lifecycleEvents);
        _service.ChatStopped += (_, e) => _ = stoppedTcs.TrySetResult(e);

        _service.Start(liveId: liveId);

        _ = await WaitForTcsResult(stoppedTcs, "ChatStopped");
        Assert.AreEqual(0, Volatile.Read(ref lifecycleEvents));
    }

    [TestMethod]
    public async Task Start_PollUpdatedThenClosed_CloseCarriesTheFinalResults()
    {
        string liveId = "PollLife001";
        string continuation = "cont_poll_01";
        _ = _mockYtHttpClient
            .Setup(c => c.GetOptionsAsync(null, null, liveId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(UtilityTestData.GetSampleLivePageHtml(liveId, "key", "cv", continuation));

        // The shapes captured on 2026-11-17: an update carries the poll; the close names it by targetPanelId.
        const string update = """
            {"updateLiveChatPollAction":{"pollToUpdate":{"pollRenderer":{"liveChatPollId":"poll-1",
            "choices":[{"text":{"runs":[{"text":"Yes"}]},"selected":false,"voteRatio":0.95},
                       {"text":{"runs":[{"text":"No"}]},"selected":false,"voteRatio":0.05}],
            "header":{"pollHeaderRenderer":{"pollQuestion":{"runs":[{"text":"Ready?"}]},
            "liveChatPollType":"LIVE_CHAT_POLL_TYPE_CREATOR"}}}}}}
            """;
        const string close =
            """{"closeLiveChatActionPanelAction":{"targetPanelId":"poll-1","skipOnDismissCommand":true}}""";
        string updateJson = UtilityTestData.WrapActionsInLiveChatResponse([update], continuation);
        string closeJson = UtilityTestData.WrapActionsInLiveChatResponse([close], null);
        _ = _mockYtHttpClient
            .SetupSequence(c =>
                c.GetLiveChatAsync(It.IsAny<FetchOptions>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync((UtilityTestData.ReadResponse(updateJson), updateJson))
            .ReturnsAsync((UtilityTestData.ReadResponse(closeJson), closeJson));

        TaskCompletionSource<PollClosedEventArgs> closedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _service.PollClosed += (_, e) => _ = closedTcs.TrySetResult(e);

        _service.Start(liveId: liveId);
        PollClosedEventArgs closed = await WaitForTcsResult(closedTcs, "PollClosed");
        _service.Stop();

        Assert.AreEqual("poll-1", closed.PollId);
        Assert.IsNotNull(closed.FinalPoll);
        Assert.HasCount(2, closed.FinalPoll.Choices);
        Assert.AreEqual(0.95, closed.FinalPoll.Choices[0].VoteRatio, 0.001);
    }

    [TestMethod]
    public async Task PollingLoop_GiftCombo_RaisesTheGiftOnceThenEachNewTotal()
    {
        string liveId = "GiftCombo001";
        string continuation = "cont_gift_01";
        _ = _mockYtHttpClient
            .Setup(c => c.GetOptionsAsync(null, null, liveId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(UtilityTestData.GetSampleLivePageHtml(liveId, "key", "cv", continuation));

        string[] combo = GiftWidgetTestData.SnowflakeHeartCombo();
        string firstJson = UtilityTestData.WrapActionsInLiveChatResponse(
            [combo[0], combo[1]],
            continuation
        );
        string laterJson = UtilityTestData.WrapActionsInLiveChatResponse(
            [.. combo[2..]],
            continuation
        );
        _ = _mockYtHttpClient
            .SetupSequence(c =>
                c.GetLiveChatAsync(It.IsAny<FetchOptions>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync((UtilityTestData.ReadResponse(firstJson), firstJson))
            .ReturnsAsync((UtilityTestData.ReadResponse(laterJson), laterJson));

        List<GiftItem> gifts = [];
        List<int> totals = [];
        TaskCompletionSource<bool> doneTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _service.GiftReceived += (_, e) => gifts.Add(e.Gift);
        _service.GiftComboUpdated += (_, e) =>
        {
            totals.Add(e.ComboCount);
            if (e.ComboCount == 5)
            {
                _ = doneTcs.TrySetResult(true);
            }
        };

        _service.Start(liveId: liveId);
        _ = await WaitForTcsResult(doneTcs, "GiftComboUpdated");
        _service.Stop();

        Assert.HasCount(1, gifts);
        Assert.AreEqual("UCcombosender0000000000", gifts[0].AuthorChannelId);
        CollectionAssert.AreEqual(new[] { 2, 3, 4, 5 }, totals);
    }

    private const string ViewSelectorHeader = """
        "header":{"liveChatHeaderRenderer":{"viewSelector":{"sortFilterSubMenuRenderer":{"subMenuItems":[
        {"title":"Top chat","selected":true,"continuation":{"reloadContinuationData":{"continuation":"top-chat"}}},
        {"title":"Live chat","selected":false,"continuation":{"reloadContinuationData":{"continuation":"all-messages"}}}]}}}},
        """;

    [TestMethod]
    public async Task Start_DefaultChatView_MovesToAllMessagesBeforeEmittingAnything()
    {
        string liveId = "ChatView001";
        _ = _mockYtHttpClient
            .Setup(c => c.GetOptionsAsync(null, null, liveId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(UtilityTestData.GetSampleLivePageHtml(liveId, "key", "cv", "top-chat"));

        // The first response's header lists Top chat (selected) then Live chat, as served on 2026-11-17.
        string topJson = UtilityTestData
            .WrapItemsInLiveChatResponse(
                [
                    $$"""{ "liveChatTextMessageRenderer": {{TextMessageTestData.SimpleTextMessage1()}} }""",
                ],
                "top-next"
            )
            .Replace(
                "\"continuations\"",
                ViewSelectorHeader + "\"continuations\"",
                StringComparison.Ordinal
            );
        string allJson = UtilityTestData.WrapItemsInLiveChatResponse(
            [
                $$"""{ "liveChatTextMessageRenderer": {{TextMessageTestData.SimpleTextMessage1()}} }""",
            ],
            null
        );
        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(o => o.Continuation == "top-chat"),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((UtilityTestData.ReadResponse(topJson), topJson));
        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(o => o.Continuation == "all-messages"),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((UtilityTestData.ReadResponse(allJson), allJson));

        int received = 0;
        TaskCompletionSource<ChatStoppedEventArgs> stopped = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _service.ChatReceived += (_, _) => Interlocked.Increment(ref received);
        _service.ChatStopped += (_, e) => _ = stopped.TrySetResult(e);

        _service.Start(liveId: liveId);
        _ = await WaitForTcsResult(stopped, "ChatStopped");

        Assert.AreEqual(
            1,
            Volatile.Read(ref received),
            "The Top chat backlog was emitted as well."
        );
        _mockYtHttpClient.Verify(
            c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(o => o.Continuation == "all-messages"),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [TestMethod]
    public async Task Start_TopChatView_StaysOnTopChat()
    {
        _ytLiveChatOptions.ChatView = ChatView.TopChat;
        string liveId = "ChatView002";
        _ = _mockYtHttpClient
            .Setup(c => c.GetOptionsAsync(null, null, liveId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(UtilityTestData.GetSampleLivePageHtml(liveId, "key", "cv", "top-chat"));

        // The first response's header lists Top chat (selected) then Live chat, as served on 2026-11-17.
        string topJson = UtilityTestData
            .WrapItemsInLiveChatResponse(
                [
                    $$"""{ "liveChatTextMessageRenderer": {{TextMessageTestData.SimpleTextMessage1()}} }""",
                ],
                null
            )
            .Replace(
                "\"continuations\"",
                ViewSelectorHeader + "\"continuations\"",
                StringComparison.Ordinal
            );
        string allJson = UtilityTestData.WrapItemsInLiveChatResponse(
            [
                $$"""{ "liveChatTextMessageRenderer": {{TextMessageTestData.SimpleTextMessage1()}} }""",
            ],
            null
        );
        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(o => o.Continuation == "top-chat"),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((UtilityTestData.ReadResponse(topJson), topJson));
        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(o => o.Continuation == "all-messages"),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((UtilityTestData.ReadResponse(allJson), allJson));

        int received = 0;
        TaskCompletionSource<ChatStoppedEventArgs> stopped = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _service.ChatReceived += (_, _) => Interlocked.Increment(ref received);
        _service.ChatStopped += (_, e) => _ = stopped.TrySetResult(e);

        _service.Start(liveId: liveId);
        _ = await WaitForTcsResult(stopped, "ChatStopped");

        Assert.AreEqual(1, Volatile.Read(ref received));
        _mockYtHttpClient.Verify(
            c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(o => o.Continuation == "all-messages"),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    private static string PlayerFixture(string fileName) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Player", fileName));

    private static string WaitingRoomPage(string livePage) =>
        livePage
            .Replace("\"isLiveNow\": true", "\"isLiveNow\": false", StringComparison.Ordinal)
            .Replace("\"isUpcoming\": false", "\"isUpcoming\": true", StringComparison.Ordinal);

    [TestMethod]
    public async Task Start_ContinuousMonitorMode_WaitsForLiveAndEmitsLifecycleEvents()
    {
        _ytLiveChatOptions.EnableContinuousLivestreamMonitor = true;
        _ytLiveChatOptions.LiveCheckFrequency = 50;

        string liveId = "ContMon0001";
        string apiKey = "apiKey_continuous_01";
        string clientVersion = "cv_continuous_01";
        string initialContinuation = "initial_continuous_01";

        string noLiveHtml = "<html><head><title>No live</title></head><body></body></html>";
        string liveHtml = UtilityTestData.GetSampleLivePageHtml(
            liveId,
            apiKey,
            clientVersion,
            initialContinuation
        );

        _ = _mockYtHttpClient
            .SetupSequence(c =>
                c.GetOptionsAsync("monitorTarget", null, null, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(noLiveHtml)
            .ReturnsAsync(liveHtml)
            .ReturnsAsync(noLiveHtml)
            .ReturnsAsync(noLiveHtml);

        string itemRendererContentJson = TextMessageTestData.SimpleTextMessage1();
        string itemObjectJson =
            $$"""{ "liveChatTextMessageRenderer": {{itemRendererContentJson}} }""";
        string endedResponseJson = UtilityTestData.StreamEndedResponse(itemObjectJson);
        LiveChatResponse endedResponse = UtilityTestData.ReadResponse(endedResponseJson);
        Assert.IsNotNull(endedResponse);

        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(fo =>
                        fo.LiveId == liveId
                        && fo.ApiKey == apiKey
                        && fo.ClientVersion == clientVersion
                        && fo.Continuation == initialContinuation
                    ),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((endedResponse, endedResponseJson));

        TaskCompletionSource<LivestreamStartedEventArgs> startedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        TaskCompletionSource<LivestreamEndedEventArgs> endedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        int chatStoppedCount = 0;
        List<string?> waiting = [];

        _service.WaitingForLivestream += (_, e) => waiting.Add(e.Handle);
        _service.LivestreamStarted += (s, e) => _ = startedTcs.TrySetResult(e);
        _service.LivestreamEnded += (s, e) => _ = endedTcs.TrySetResult(e);
        _service.ChatStopped += (s, e) => Interlocked.Increment(ref chatStoppedCount);

        _service.Start(handle: "monitorTarget");

        LivestreamStartedEventArgs startedArgs = await WaitForTcsResult(
            startedTcs,
            "LivestreamStarted"
        );
        LivestreamEndedEventArgs endedArgs = await WaitForTcsResult(endedTcs, "LivestreamEnded");

        Assert.AreEqual(liveId, startedArgs.LiveId);
        Assert.AreEqual(liveId, endedArgs.LiveId);
        Assert.AreEqual("monitorTarget", waiting[0], "The offline channel reads as waiting.");
        Assert.AreEqual(
            0,
            chatStoppedCount,
            "Continuous monitor mode should not stop the service when a livestream ends."
        );

        _service.Stop();
    }

    [TestMethod]
    public async Task Start_ContinuousMonitorMode_RequireActiveBroadcast_SkipsScheduledUntilLive()
    {
        _ytLiveChatOptions.EnableContinuousLivestreamMonitor = true;
        _ytLiveChatOptions.LiveCheckFrequency = 50;
        _ytLiveChatOptions.RequireActiveBroadcastForAutoDetectedStream = true;

        string scheduledLiveId = "SchedCh0001";
        string expectedLiveId = "ActBroad001";
        string apiKey = "apiKey_monitor_active_01";
        string clientVersion = "cv_monitor_active_01";
        string continuation = "cont_monitor_active_01";

        string scheduledHtml = $$"""
            <!DOCTYPE html><html><head>
            <link rel="canonical" href="https://www.youtube.com/watch?v={{scheduledLiveId}}">
            <script>
            window.ytcfg.set({
                "INNERTUBE_API_KEY": "{{apiKey}}",
                "INNERTUBE_CONTEXT_CLIENT_VERSION": "{{clientVersion}}",
                "isLiveNow": false,
                "isUpcoming": true,
                "INITIAL_DATA": { "contents": { "twoColumnWatchNextResults": { "conversationBar": { "liveChatRenderer": { "continuations": [ { "reloadContinuationData": { "continuation": "{{continuation}}" } }]} } } } }
            });
            </script></head><body></body></html>
            """;

        string liveHtml = UtilityTestData.GetSampleLivePageHtml(
            expectedLiveId,
            apiKey,
            clientVersion,
            continuation
        );

        _ = _mockYtHttpClient
            .SetupSequence(c =>
                c.GetOptionsAsync("monitorTarget", null, null, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(scheduledHtml)
            .ReturnsAsync(liveHtml)
            .ReturnsAsync(scheduledHtml);

        string itemRendererContentJson = TextMessageTestData.SimpleTextMessage1();
        string itemObjectJson =
            $$"""{ "liveChatTextMessageRenderer": {{itemRendererContentJson}} }""";
        string endedResponseJson = UtilityTestData.StreamEndedResponse(itemObjectJson);
        LiveChatResponse endedResponse = UtilityTestData.ReadResponse(endedResponseJson);
        Assert.IsNotNull(endedResponse);

        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(fo => fo.LiveId == expectedLiveId),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((endedResponse, endedResponseJson));

        TaskCompletionSource<LivestreamStartedEventArgs> startedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _service.LivestreamStarted += (_, e) => _ = startedTcs.TrySetResult(e);

        _service.Start(handle: "monitorTarget");

        LivestreamStartedEventArgs startedArgs = await WaitForTcsResult(
            startedTcs,
            "LivestreamStarted"
        );
        Assert.AreEqual(expected: expectedLiveId, actual: startedArgs.LiveId);

        _mockYtHttpClient.Verify(
            c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(fo => fo.LiveId == scheduledLiveId),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );

        _service.Stop();
    }

    [TestMethod]
    public async Task Start_ContinuousMonitorMode_PrefersLiveCandidateFromStreamsPage()
    {
        _ytLiveChatOptions.EnableContinuousLivestreamMonitor = true;
        _ytLiveChatOptions.LiveCheckFrequency = 50;
        _ytLiveChatOptions.RequireActiveBroadcastForAutoDetectedStream = true;

        string liveCandidate = "LIVECAND001";
        string scheduledCandidate = "SCHEDCND001";
        string apiKey = "apiKey_streams_01";
        string clientVersion = "cv_streams_01";
        string continuation = "cont_streams_01";

        string streamsHtml = """
            <html><body><script>
            {"videoRenderer":{"videoId":"__SCHEDULED__","thumbnailOverlayTimeStatusRenderer":{"style":"UPCOMING"},"upcomingEventData":{"startTime":"1771405200"},"shortViewCountText":{"simpleText":"29 waiting"}}}
            {"videoRenderer":{"videoId":"__LIVE__","thumbnailOverlayTimeStatusRenderer":{"style":"LIVE"},"shortViewCountText":{"simpleText":"10K watching"}}}
            </script></body></html>
            """.Replace("__SCHEDULED__", scheduledCandidate, StringComparison.Ordinal).Replace(
            "__LIVE__",
            liveCandidate,
            StringComparison.Ordinal
        );

        string livePageHtml = UtilityTestData.GetSampleLivePageHtml(
            liveCandidate,
            apiKey,
            clientVersion,
            continuation
        );

        _ = _mockYtHttpClient
            .Setup(c => c.GetStreamsPageAsync("monitorTarget", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(streamsHtml);

        _ = _mockYtHttpClient
            .Setup(c => c.GetOptionsAsync(null, null, liveCandidate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(livePageHtml);

        string itemRendererContentJson = TextMessageTestData.SimpleTextMessage1();
        string itemObjectJson =
            $$"""{ "liveChatTextMessageRenderer": {{itemRendererContentJson}} }""";
        string endedResponseJson = UtilityTestData.StreamEndedResponse(itemObjectJson);
        LiveChatResponse endedResponse = UtilityTestData.ReadResponse(endedResponseJson);
        Assert.IsNotNull(endedResponse);

        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(fo => fo.LiveId == liveCandidate),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((endedResponse, endedResponseJson));

        TaskCompletionSource<LivestreamStartedEventArgs> startedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _service.LivestreamStarted += (_, e) => _ = startedTcs.TrySetResult(e);

        _service.Start(handle: "monitorTarget");

        LivestreamStartedEventArgs startedArgs = await WaitForTcsResult(
            startedTcs,
            "LivestreamStarted"
        );
        Assert.AreEqual(expected: liveCandidate, actual: startedArgs.LiveId);

        _mockYtHttpClient.Verify(
            c => c.GetOptionsAsync(null, null, scheduledCandidate, It.IsAny<CancellationToken>()),
            Times.Never
        );
        _service.Stop();
    }

    [TestMethod]
    public async Task Start_ContinuousMonitorMode_FreeChatRoom_MovesToTheStreamThatGoesLive()
    {
        _ytLiveChatOptions.EnableContinuousLivestreamMonitor = true;
        _ytLiveChatOptions.LiveCheckFrequency = 50;
        const string freeChat = "FREECHAT001";
        const string liveStream = "LIVECAND002";
        const string continuation = "cont_free_chat";
        const string upcomingEntry = """
            {"videoRenderer":{"videoId":"FREECHAT001","thumbnailOverlayTimeStatusRenderer":{"style":"UPCOMING"},"upcomingEventData":{"startTime":"1771405200"},"shortViewCountText":{"simpleText":"29 waiting"}}}
            """;
        const string liveEntry = """
            {"videoRenderer":{"videoId":"LIVECAND002","thumbnailOverlayTimeStatusRenderer":{"style":"LIVE"},"shortViewCountText":{"simpleText":"10K watching"}}}
            """;
        _ = _mockYtHttpClient
            .SetupSequence(c =>
                c.GetStreamsPageAsync("monitorTarget", null, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync($"<html><body><script>{upcomingEntry}</script></body></html>")
            .ReturnsAsync($"<html><body><script>{upcomingEntry}</script></body></html>")
            .ReturnsAsync($"<html><body><script>{upcomingEntry}{liveEntry}</script></body></html>")
            .ReturnsAsync($"<html><body><script>{upcomingEntry}{liveEntry}</script></body></html>");
        _ = _mockYtHttpClient
            .Setup(c => c.GetOptionsAsync(null, null, freeChat, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                WaitingRoomPage(
                    UtilityTestData.GetSampleLivePageHtml(freeChat, "key", "cv", continuation)
                )
            );
        _ = _mockYtHttpClient
            .Setup(c => c.GetOptionsAsync(null, null, liveStream, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                UtilityTestData.GetSampleLivePageHtml(liveStream, "key", "cv", continuation)
            );
        _ = _mockYtHttpClient
            .Setup(c => c.GetPlayerAsync(It.IsAny<FetchOptions>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(PlayerFixture("waiting.rUEyequT3ro.2026-11-17.json"));
        string continuingJson = UtilityTestData.WrapItemsInLiveChatResponse([], continuation);
        _ = _mockYtHttpClient
            .Setup(c => c.GetLiveChatAsync(It.IsAny<FetchOptions>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => (UtilityTestData.ReadResponse(continuingJson), continuingJson));

        List<string> pages = [];
        int ended = 0;
        TaskCompletionSource<LivestreamStartedEventArgs> started = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _service.InitialPageLoaded += (_, e) => pages.Add(e.LiveId);
        _service.LivestreamEnded += (_, _) => Interlocked.Increment(ref ended);
        _service.LivestreamStarted += (_, e) => _ = started.TrySetResult(e);

        _service.Start(handle: "monitorTarget");

        LivestreamStartedEventArgs args = await WaitForTcsResult(started, "LivestreamStarted");
        Assert.AreEqual(liveStream, args.LiveId);
        CollectionAssert.AreEqual(new[] { freeChat, liveStream }, pages.Take(2).ToArray());
        Assert.AreEqual(0, Volatile.Read(ref ended), "The free chat never was a stream.");
        _service.Stop();
    }

    [TestMethod]
    public async Task Start_ContinuousMonitorMode_RealSnapshotStreams_SelectsActiveLiveId()
    {
        _ytLiveChatOptions.EnableContinuousLivestreamMonitor = true;
        _ytLiveChatOptions.LiveCheckFrequency = 50;
        _ytLiveChatOptions.RequireActiveBroadcastForAutoDetectedStream = true;

        const string expectedLiveId = "17PFTNoO_RE";

        _ = _mockYtHttpClient
            .Setup(c => c.GetStreamsPageAsync("monitorTarget", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(WebSnapshotTestData.StreamsPageSnapshotFragments());

        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetOptionsAsync(null, null, expectedLiveId, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(WebSnapshotTestData.BijouLivePageSnapshot());

        string itemObjectJson =
            $$"""{ "liveChatTextMessageRenderer": {{TextMessageTestData.SimpleTextMessage1()}} }""";
        string endedResponseJson = UtilityTestData.StreamEndedResponse(itemObjectJson);
        LiveChatResponse endedResponse = UtilityTestData.ReadResponse(endedResponseJson);
        Assert.IsNotNull(endedResponse);

        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(fo => fo.LiveId == expectedLiveId),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((endedResponse, endedResponseJson));

        TaskCompletionSource<LivestreamStartedEventArgs> startedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _service.LivestreamStarted += (_, e) => _ = startedTcs.TrySetResult(e);

        _service.Start(handle: "monitorTarget");

        LivestreamStartedEventArgs startedArgs = await WaitForTcsResult(
            startedTcs,
            "LivestreamStarted_RealSnapshotStreams"
        );
        Assert.AreEqual(expectedLiveId, startedArgs.LiveId);

        _service.Stop();
    }

    [TestMethod]
    public async Task Start_ContinuousMonitorMode_RealSnapshotUpcoming_SelectsNearestUpcomingWhenActiveOnlyOff()
    {
        _ytLiveChatOptions.EnableContinuousLivestreamMonitor = true;
        _ytLiveChatOptions.LiveCheckFrequency = 50;
        _ytLiveChatOptions.RequireActiveBroadcastForAutoDetectedStream = false;

        const string expectedUpcomingLiveId = "oPOBYMu2zk8";

        _ = _mockYtHttpClient
            .Setup(c => c.GetStreamsPageAsync("monitorTarget", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(WebSnapshotTestData.HakosStreamsSnapshotFragments());

        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetOptionsAsync(null, null, expectedUpcomingLiveId, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(WebSnapshotTestData.HakosLivePageSnapshot());

        string itemObjectJson =
            $$"""{ "liveChatTextMessageRenderer": {{TextMessageTestData.SimpleTextMessage1()}} }""";
        string endedResponseJson = UtilityTestData.StreamEndedResponse(itemObjectJson);
        LiveChatResponse endedResponse = UtilityTestData.ReadResponse(endedResponseJson);
        Assert.IsNotNull(endedResponse);

        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(fo => fo.LiveId == expectedUpcomingLiveId),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((endedResponse, endedResponseJson));

        TaskCompletionSource<InitialPageLoadedEventArgs> loadedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        int started = 0;
        _service.InitialPageLoaded += (_, e) => _ = loadedTcs.TrySetResult(e);
        _service.LivestreamStarted += (_, _) => Interlocked.Increment(ref started);

        _service.Start(handle: "monitorTarget");

        InitialPageLoadedEventArgs loadedArgs = await WaitForTcsResult(
            loadedTcs,
            "InitialPageLoaded_UpcomingSnapshot"
        );
        _service.Stop();

        // The upcoming stream's chat is attached, but it is not broadcasting, so it has not started.
        Assert.AreEqual(expectedUpcomingLiveId, loadedArgs.LiveId);
        Assert.AreEqual(0, Volatile.Read(ref started));
    }

    [TestMethod]
    public async Task Start_ContinuousMonitorMode_AkiUpcomingOnly_ActiveOnlyWaitsWithoutStarting()
    {
        _ytLiveChatOptions.EnableContinuousLivestreamMonitor = true;
        _ytLiveChatOptions.LiveCheckFrequency = 50;
        _ytLiveChatOptions.RequireActiveBroadcastForAutoDetectedStream = true;

        string streamsHtml = WebSnapshotTestData.LoadWebSnapshot(
            "AkiRosenthal.streams.2026-02-17.html"
        );
        string liveHtml = WebSnapshotTestData.LoadWebSnapshot("AkiRosenthal.live.2026-02-17.html");

        _ = _mockYtHttpClient
            .Setup(c => c.GetStreamsPageAsync("monitorTarget", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(streamsHtml);
        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetOptionsAsync("monitorTarget", null, null, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(liveHtml);

        bool started = false;
        _service.LivestreamStarted += (_, _) => started = true;

        _service.Start(handle: "monitorTarget");
        await Task.Delay(300);

        Assert.IsFalse(
            started,
            "Active-only monitor should not start for upcoming-only snapshots."
        );
        _mockYtHttpClient.Verify(
            c => c.GetLiveChatAsync(It.IsAny<FetchOptions>(), It.IsAny<CancellationToken>()),
            Times.Never
        );

        _service.Stop();
    }

    [TestMethod]
    public async Task Start_ContinuousMonitorMode_IofiUpcomingOnly_ActiveOnlyWaitsWithoutStarting()
    {
        _ytLiveChatOptions.EnableContinuousLivestreamMonitor = true;
        _ytLiveChatOptions.LiveCheckFrequency = 50;
        _ytLiveChatOptions.RequireActiveBroadcastForAutoDetectedStream = true;

        string streamsHtml = WebSnapshotTestData.LoadWebSnapshot(
            "AiraniIofifteen.streams.2026-02-17.html"
        );
        string liveHtml = WebSnapshotTestData.LoadWebSnapshot(
            "AiraniIofifteen.live.2026-02-17.html"
        );

        _ = _mockYtHttpClient
            .Setup(c => c.GetStreamsPageAsync("monitorTarget", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(streamsHtml);
        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetOptionsAsync("monitorTarget", null, null, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(liveHtml);

        bool started = false;
        _service.LivestreamStarted += (_, _) => started = true;

        _service.Start(handle: "monitorTarget");
        await Task.Delay(300);

        Assert.IsFalse(
            started,
            "Active-only monitor should not start for upcoming-only snapshots."
        );
        _mockYtHttpClient.Verify(
            c => c.GetLiveChatAsync(It.IsAny<FetchOptions>(), It.IsAny<CancellationToken>()),
            Times.Never
        );

        _service.Stop();
    }

    [TestMethod]
    public async Task Start_ContinuousMonitorMode_LiveMembersOnlyCandidate_RaisesInaccessibleAndTemporarilySkipsCandidate()
    {
        _ytLiveChatOptions.EnableContinuousLivestreamMonitor = true;
        _ytLiveChatOptions.LiveCheckFrequency = 50;
        _ytLiveChatOptions.RequireActiveBroadcastForAutoDetectedStream = true;

        const string inaccessibleLiveId = "qS50yDHZOx4";
        string streamsHtml = WebSnapshotTestData.LoadWebSnapshot(
            "AkiRosenthal.streams.2026-02-17.current.html"
        );
        string inaccessibleWatchHtml = WebSnapshotTestData.LoadWebSnapshot(
            "AkiRosenthal.memberlive.qS50yDHZOx4.2026-02-17.html"
        );
        string fallbackLiveHtml = WebSnapshotTestData.LoadWebSnapshot(
            "AkiRosenthal.live.2026-02-17.current.html"
        );

        _ = _mockYtHttpClient
            .Setup(c => c.GetStreamsPageAsync("monitorTarget", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(streamsHtml);
        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetOptionsAsync(null, null, inaccessibleLiveId, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(inaccessibleWatchHtml);
        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetOptionsAsync("monitorTarget", null, null, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(fallbackLiveHtml);

        TaskCompletionSource<LivestreamInaccessibleEventArgs> inaccessibleTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        int inaccessibleEventCount = 0;

        _service.LivestreamInaccessible += (_, e) =>
        {
            _ = Interlocked.Increment(ref inaccessibleEventCount);
            _ = inaccessibleTcs.TrySetResult(e);
        };

        _service.Start(handle: "monitorTarget");

        LivestreamInaccessibleEventArgs inaccessibleArgs = await WaitForTcsResult(
            inaccessibleTcs,
            "LivestreamInaccessible"
        );
        Assert.AreEqual(inaccessibleLiveId, inaccessibleArgs.LiveId);
        Assert.IsTrue(
            (inaccessibleArgs.Reason ?? string.Empty).Contains(
                "members-only",
                StringComparison.OrdinalIgnoreCase
            )
        );

        await Task.Delay(220);
        Assert.AreEqual(
            1,
            inaccessibleEventCount,
            "Inaccessible livestream event should only fire once per candidate while it remains filtered."
        );

        _mockYtHttpClient.Verify(
            c => c.GetOptionsAsync(null, null, inaccessibleLiveId, It.IsAny<CancellationToken>()),
            Times.Once
        );
        _mockYtHttpClient.Verify(
            c => c.GetLiveChatAsync(It.IsAny<FetchOptions>(), It.IsAny<CancellationToken>()),
            Times.Never
        );

        _service.Stop();
    }

    [TestMethod]
    public async Task Start_ContinuousMonitorMode_IgnoresConfiguredAutoDetectedLiveIds()
    {
        _ytLiveChatOptions.EnableContinuousLivestreamMonitor = true;
        _ytLiveChatOptions.LiveCheckFrequency = 50;
        _ytLiveChatOptions.IgnoredAutoDetectedLiveIds.Add("IgnoreLv001");

        string ignoredLiveId = "IgnoreLv001";
        string selectedLiveId = "SelectLv002";
        string apiKey = "apiKey_monitor_ignore_01";
        string clientVersion = "cv_monitor_ignore_01";
        string continuation = "cont_monitor_ignore_01";

        string ignoredHtml = UtilityTestData.GetSampleLivePageHtml(
            ignoredLiveId,
            apiKey,
            clientVersion,
            continuation
        );
        string selectedHtml = UtilityTestData.GetSampleLivePageHtml(
            selectedLiveId,
            apiKey,
            clientVersion,
            continuation
        );

        _ = _mockYtHttpClient
            .SetupSequence(c =>
                c.GetOptionsAsync("monitorTarget", null, null, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(ignoredHtml)
            .ReturnsAsync(selectedHtml)
            .ReturnsAsync(ignoredHtml);

        string itemRendererContentJson = TextMessageTestData.SimpleTextMessage1();
        string itemObjectJson =
            $$"""{ "liveChatTextMessageRenderer": {{itemRendererContentJson}} }""";
        string endedResponseJson = UtilityTestData.StreamEndedResponse(itemObjectJson);
        LiveChatResponse endedResponse = UtilityTestData.ReadResponse(endedResponseJson);
        Assert.IsNotNull(endedResponse);

        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(fo => fo.LiveId == selectedLiveId),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((endedResponse, endedResponseJson));

        TaskCompletionSource<LivestreamStartedEventArgs> startedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _service.LivestreamStarted += (_, e) => _ = startedTcs.TrySetResult(e);

        _service.Start(handle: "monitorTarget");

        LivestreamStartedEventArgs startedArgs = await WaitForTcsResult(
            startedTcs,
            "LivestreamStarted"
        );
        Assert.AreEqual(expected: selectedLiveId, actual: startedArgs.LiveId);

        _mockYtHttpClient.Verify(
            c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(fo => fo.LiveId == ignoredLiveId),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );

        _service.Stop();
    }

    [TestMethod]
    public async Task Start_GetOptionsAsyncThrows_ErrorEventFiredAndChatStopped()
    {
        string liveId = "FailLive002";
        HttpRequestException httpException = new(
            "Simulated network failure during GetOptionsAsync"
        );
        string expectedInnerExceptionMessage =
            $"Failed to initialize from YouTube page: {httpException.Message}";

        _ = _mockYtHttpClient
            .Setup(c => c.GetOptionsAsync(null, null, liveId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(httpException);

        TaskCompletionSource<ErrorOccurredEventArgs> errorTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        TaskCompletionSource<ChatStoppedEventArgs> stoppedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _service.ErrorOccurred += (s, e) => errorTcs.TrySetResult(e);
        _service.ChatStopped += (s, e) => stoppedTcs.TrySetResult(e);

        _service.Start(liveId: liveId);

        ErrorOccurredEventArgs errorArgs = await WaitForTcsResult(errorTcs, "ErrorOccurred");
        Assert.IsNotNull(errorArgs);
        _ = Assert.IsInstanceOfType<InvalidOperationException>(errorArgs.GetException());
        Assert.AreEqual(expectedInnerExceptionMessage, errorArgs.GetException().Message);
        Assert.AreEqual(httpException, errorArgs.GetException().InnerException);

        ChatStoppedEventArgs stoppedArgs = await WaitForTcsResult(stoppedTcs, "ChatStopped");
        Assert.IsNotNull(stoppedArgs);
        string expectedReason = $"Critical error: {expectedInnerExceptionMessage}";
        Assert.AreEqual(expectedReason, stoppedArgs.Reason);
    }

    [TestMethod]
    public async Task PollingLoop_ReceivesMultipleItemsAndUpdatesContinuation()
    {
        string liveId = "PollLoop002";
        string apiKey = "key_MultiPoll_02";
        string clientVersion = "cv_MultiPoll_02";
        string initialContinuationFromHtml = "cont_Multi_A_02";
        string continuationAfterFirstPoll = "cont_Multi_B_02";
        string continuationAfterSecondPoll = "cont_Multi_C_02"; // For third poll if added

        _mockLogger.Object.LogInformation("[{TestName}] Setting up mocks.", TestContext.TestName);

        string pageHtml = UtilityTestData.GetSampleLivePageHtml(
            liveId,
            apiKey,
            clientVersion,
            initialContinuationFromHtml
        );
        _ = _mockYtHttpClient
            .Setup(client =>
                client.GetOptionsAsync(null, null, liveId, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(pageHtml);

        // First Poll Setup
        string renderer1Content = TextMessageTestData.SimpleTextMessage1();
        string item1Json = $$"""{ "liveChatTextMessageRenderer": {{renderer1Content}} }""";
        string response1Json = UtilityTestData.WrapItemsInLiveChatResponse(
            [item1Json],
            continuationAfterFirstPoll
        );
        LiveChatResponse liveChatResponse1 = UtilityTestData.ReadResponse(response1Json);
        Assert.IsNotNull(liveChatResponse1);
        _mockYtHttpClient
            .Setup(client =>
                client.GetLiveChatAsync(
                    It.Is<FetchOptions>(fo =>
                        fo.Continuation == initialContinuationFromHtml && fo.ApiKey == apiKey
                    ),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((liveChatResponse1, response1Json))
            .Verifiable("First poll was not executed with correct parameters.");

        // Second Poll Setup
        string renderer2Content = TextMessageTestData.TextMessageWithStandardEmoji();
        string item2Json = $$"""{ "liveChatTextMessageRenderer": {{renderer2Content}} }""";
        string response2Json = UtilityTestData.WrapItemsInLiveChatResponse(
            [item2Json],
            continuationAfterSecondPoll
        );
        LiveChatResponse liveChatResponse2 = UtilityTestData.ReadResponse(response2Json);
        Assert.IsNotNull(liveChatResponse2);
        _mockYtHttpClient
            .Setup(client =>
                client.GetLiveChatAsync(
                    It.Is<FetchOptions>(fo =>
                        fo.Continuation == continuationAfterFirstPoll && fo.ApiKey == apiKey
                    ),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((liveChatResponse2, response2Json))
            .Verifiable("Second poll was not executed with correct parameters.");

        List<ChatItem> receivedItems = [];
        TaskCompletionSource<bool> initialPageLoadedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        TaskCompletionSource<bool> firstItemReceivedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        TaskCompletionSource<bool> secondItemReceivedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );

        _service.InitialPageLoaded += (s, e) => initialPageLoadedTcs.TrySetResult(true);
        _service.ChatReceived += (s, e) =>
        {
            receivedItems.Add(e.ChatItem);
            if (e.ChatItem.Id == "MSG_ID_SIMPLE_01")
                _ = firstItemReceivedTcs.TrySetResult(true);
            if (e.ChatItem.Id == "MSG_ID_STD_EMOJI_01")
                _ = secondItemReceivedTcs.TrySetResult(true);
        };

        _service.Start(liveId: liveId);

        _ = await WaitForTcsResult(initialPageLoadedTcs, "InitialPageLoaded_Multi");
        _ = await WaitForTcsResult(firstItemReceivedTcs, "FirstItem_Multi");
        _ = await WaitForTcsResult(secondItemReceivedTcs, "SecondItem_Multi");

        Assert.AreEqual(2, receivedItems.Count);
        Assert.AreEqual("MSG_ID_SIMPLE_01", receivedItems[0].Id);
        Assert.AreEqual("MSG_ID_STD_EMOJI_01", receivedItems[1].Id);

        _mockYtHttpClient.VerifyAll();
    }

    [TestMethod]
    public async Task PollingLoop_StreamEnds_ChatStoppedEventFired()
    {
        string liveId = "EndStrm0004";
        string initialCont = "contFinal004";
        string apiKey = "keyFinal004";
        string clientVersion = "cvFinal004";
        string rendererContent = TextMessageTestData.SimpleTextMessage1();
        string itemObjectJson = $$"""{ "liveChatTextMessageRenderer": {{rendererContent}} }""";

        _ = _mockYtHttpClient
            .Setup(c => c.GetOptionsAsync(null, null, liveId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                UtilityTestData.GetSampleLivePageHtml(liveId, apiKey, clientVersion, initialCont)
            );

        string responseJson = UtilityTestData.StreamEndedResponse(itemObjectJson);
        LiveChatResponse liveChatResponse = UtilityTestData.ReadResponse(responseJson);
        Assert.IsNotNull(liveChatResponse);
        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(fo =>
                        fo.Continuation == initialCont && fo.ApiKey == apiKey
                    ),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((liveChatResponse, responseJson));

        TaskCompletionSource<ChatStoppedEventArgs> stoppedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        TaskCompletionSource<bool> receivedItemTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        TaskCompletionSource<bool> initialPageLoadedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );

        _service.InitialPageLoaded += (s, e) => initialPageLoadedTcs.TrySetResult(true);
        _service.ChatReceived += (s, e) => receivedItemTcs.TrySetResult(true);
        _service.ChatStopped += (s, e) => stoppedTcs.TrySetResult(e);

        _service.Start(liveId: liveId);

        _ = await WaitForTcsResult(initialPageLoadedTcs, "InitialPageLoaded_StreamEnd");
        _ = await WaitForTcsResult(receivedItemTcs, "ReceivedItem_StreamEnd");

        ChatStoppedEventArgs stoppedArgs = await WaitForTcsResult(
            stoppedTcs,
            "ChatStopped_StreamEnd"
        );
        Assert.IsNotNull(stoppedArgs);
        Assert.AreEqual("Stream ended or continuation lost", stoppedArgs.Reason);
    }

    // --- New Service Tests for SuperChat and Membership ---
    [TestMethod]
    public async Task PollingLoop_ReceivesSuperChat_EventFiredWithCorrectData()
    {
        string liveId = "SupChat0001";
        string apiKey = "apiKeySC";
        string clientVersion = "cvSC";
        string initialCont = "initialContSC";
        string nextCont = "nextContSC";

        _ = _mockYtHttpClient
            .Setup(c => c.GetOptionsAsync(null, null, liveId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                UtilityTestData.GetSampleLivePageHtml(liveId, apiKey, clientVersion, initialCont)
            );

        string superChatRendererJson = SuperChatTestData.SuperChatMessageFromLatestLog(); // Uses $10.00 SC
        string itemObjectJson =
            $$"""{ "liveChatPaidMessageRenderer": {{superChatRendererJson}} }""";
        string responseJson = UtilityTestData.WrapItemsInLiveChatResponse(
            [itemObjectJson],
            nextCont
        );
        LiveChatResponse liveChatResponse = UtilityTestData.ReadResponse(responseJson);
        Assert.IsNotNull(liveChatResponse);

        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(fo =>
                        fo.Continuation == initialCont && fo.ApiKey == apiKey
                    ),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((liveChatResponse, responseJson));

        TaskCompletionSource<ChatReceivedEventArgs> chatReceivedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _service.InitialPageLoaded += (s, e) =>
            _mockLogger.Object.LogInformation("Initial Page Loaded for SC Test");
        _service.ChatReceived += (s, e) => chatReceivedTcs.TrySetResult(e);

        _service.Start(liveId: liveId);

        ChatReceivedEventArgs receivedArgs = await WaitForTcsResult(
            chatReceivedTcs,
            "SuperChatReceived"
        );
        Assert.IsNotNull(receivedArgs.ChatItem);
        Assert.AreEqual("SC_ID_LATEST_01", receivedArgs.ChatItem.Id);
        Assert.IsNotNull(receivedArgs.ChatItem.Superchat);
        Assert.AreEqual("$10.00", receivedArgs.ChatItem.Superchat.AmountString);
        Assert.AreEqual(10.00m, receivedArgs.ChatItem.Superchat.AmountValue);
        Assert.AreEqual("USD", receivedArgs.ChatItem.Superchat.Currency);
    }

    [TestMethod]
    public async Task PollingLoop_ReceivesNewMember_EventFiredWithCorrectData()
    {
        string liveId = "NewMemb0001";
        string apiKey = "apiKeyNM";
        string clientVersion = "cvNM";
        string initialCont = "initialContNM";
        string nextCont = "nextContNM";

        _ = _mockYtHttpClient
            .Setup(c => c.GetOptionsAsync(null, null, liveId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                UtilityTestData.GetSampleLivePageHtml(liveId, apiKey, clientVersion, initialCont)
            );

        string newMemberRendererJson = MembershipTestData.NewMemberChickenMcNugget();
        string itemObjectJson =
            $$"""{ "liveChatMembershipItemRenderer": {{newMemberRendererJson}} }""";
        string responseJson = UtilityTestData.WrapItemsInLiveChatResponse(
            [itemObjectJson],
            nextCont
        );
        LiveChatResponse liveChatResponse = UtilityTestData.ReadResponse(responseJson);
        Assert.IsNotNull(liveChatResponse);

        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(fo =>
                        fo.Continuation == initialCont && fo.ApiKey == apiKey
                    ),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((liveChatResponse, responseJson));

        TaskCompletionSource<ChatReceivedEventArgs> chatReceivedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _service.InitialPageLoaded += (s, e) =>
            _mockLogger.Object.LogInformation("Initial Page Loaded for New Member Test");
        _service.ChatReceived += (s, e) => chatReceivedTcs.TrySetResult(e);

        _service.Start(liveId: liveId);

        ChatReceivedEventArgs receivedArgs = await WaitForTcsResult(
            chatReceivedTcs,
            "NewMemberReceived"
        );
        Assert.IsNotNull(receivedArgs.ChatItem);
        Assert.AreEqual("NEW_MEMBER_CHICKEN_ID", receivedArgs.ChatItem.Id);
        Assert.IsNotNull(receivedArgs.ChatItem.MembershipDetails);
        Assert.AreEqual(MembershipEventType.New, receivedArgs.ChatItem.MembershipDetails.EventType);
        Assert.AreEqual("The Plusers", receivedArgs.ChatItem.MembershipDetails.LevelName);
        Assert.AreEqual(
            "Member (6 months)",
            receivedArgs.ChatItem.MembershipDetails.MembershipBadgeLabel
        );
        Assert.IsTrue(receivedArgs.ChatItem.IsMembership);
    }

    [TestMethod]
    public async Task PollingLoop_RawActionReceived_MapsParsedAndUnsupportedActions()
    {
        string liveId = "RawActn0001";
        string apiKey = "apiKeyRA";
        string clientVersion = "cvRA";
        string initialCont = "initialContRA";
        string nextCont = "nextContRA";

        _ = _mockYtHttpClient
            .Setup(c => c.GetOptionsAsync(null, null, liveId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                UtilityTestData.GetSampleLivePageHtml(liveId, apiKey, clientVersion, initialCont)
            );

        string textItemJson =
            $$"""{ "liveChatTextMessageRenderer": {{TextMessageTestData.SimpleTextMessage1()}} }""";
        string addTextActionJson = $$"""
            {
              "addChatItemAction": {
                "item": {{textItemJson}},
                "clientId": "CLIENT_ID_RAW_ACTIONS_01"
              }
            }
            """;

        string removeActionJson = ActionTestData.RemoveChatItem();
        string responseJson = UtilityTestData.WrapActionsInLiveChatResponse(
            [addTextActionJson, removeActionJson],
            nextCont
        );
        LiveChatResponse liveChatResponse = UtilityTestData.ReadResponse(responseJson);
        Assert.IsNotNull(liveChatResponse);

        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(fo =>
                        fo.Continuation == initialCont && fo.ApiKey == apiKey
                    ),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((liveChatResponse, responseJson));

        List<RawActionReceivedEventArgs> rawActionEvents = [];
        TaskCompletionSource<bool> chatReceivedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        TaskCompletionSource<bool> rawReceivedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );

        _service.ChatReceived += (s, e) =>
        {
            if (e.ChatItem.Id == "MSG_ID_SIMPLE_01")
            {
                _ = chatReceivedTcs.TrySetResult(true);
            }
        };
        _service.RawActionReceived += (s, e) =>
        {
            rawActionEvents.Add(e);
            if (rawActionEvents.Count >= 2)
            {
                _ = rawReceivedTcs.TrySetResult(true);
            }
        };

        _service.Start(liveId: liveId);

        _ = await WaitForTcsResult(chatReceivedTcs, "ChatReceived_RawAction");
        _ = await WaitForTcsResult(rawReceivedTcs, "RawActionReceived_RawAction");

        Assert.AreEqual(2, rawActionEvents.Count);
        Assert.IsNotNull(rawActionEvents[0].ParsedChatItem);
        Assert.AreEqual("MSG_ID_SIMPLE_01", rawActionEvents[0].ParsedChatItem!.Id);
        Assert.IsNull(rawActionEvents[1].ParsedChatItem);
    }

    [TestMethod]
    public async Task PollingLoop_RawActionReceived_PollUpdateIsRawOnlyAndTickerGiftParses()
    {
        string liveId = "RawPoll0001";
        string apiKey = "apiKeyRAPT";
        string clientVersion = "cvRAPT";
        string initialCont = "initialContRAPT";
        string nextCont = "nextContRAPT";

        _ = _mockYtHttpClient
            .Setup(c => c.GetOptionsAsync(null, null, liveId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                UtilityTestData.GetSampleLivePageHtml(liveId, apiKey, clientVersion, initialCont)
            );

        string responseJson = UtilityTestData.WrapActionsInLiveChatResponse(
            [
                RawActionLog9To15TestData.UpdateLiveChatPollActionFromLog(),
                RawActionLog9To15TestData.TickerGiftPurchaseFromLog(),
            ],
            nextCont
        );
        LiveChatResponse liveChatResponse = UtilityTestData.ReadResponse(responseJson);
        Assert.IsNotNull(liveChatResponse);

        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(fo =>
                        fo.Continuation == initialCont && fo.ApiKey == apiKey
                    ),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((liveChatResponse, responseJson));

        List<RawActionReceivedEventArgs> rawActionEvents = [];
        TaskCompletionSource<bool> rawReceivedTcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );

        _service.RawActionReceived += (s, e) =>
        {
            rawActionEvents.Add(e);
            if (rawActionEvents.Count >= 2)
            {
                _ = rawReceivedTcs.TrySetResult(true);
            }
        };

        _service.Start(liveId: liveId);

        _ = await WaitForTcsResult(rawReceivedTcs, "RawActionReceived_PollAndTickerGift");

        Assert.AreEqual(2, rawActionEvents.Count);
        Assert.IsNull(rawActionEvents[0].ParsedChatItem);
        ChatItem? parsedTickerGift = rawActionEvents[1].ParsedChatItem;
        Assert.IsNotNull(parsedTickerGift);
        Assert.IsTrue(parsedTickerGift.IsTicker);
        Assert.IsNotNull(parsedTickerGift.MembershipDetails);
        Assert.AreEqual(
            MembershipEventType.GiftPurchase,
            parsedTickerGift.MembershipDetails!.EventType
        );
    }

    [TestMethod]
    public async Task StreamChatItemsAsync_YieldsParsedItems()
    {
        string liveId = "StrItems001";
        string apiKey = "apiKeyStreamItems";
        string clientVersion = "cvStreamItems";
        string initialCont = "initialContStreamItems";
        string nextCont = "nextContStreamItems";

        _ = _mockYtHttpClient
            .Setup(c => c.GetOptionsAsync(null, null, liveId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                UtilityTestData.GetSampleLivePageHtml(liveId, apiKey, clientVersion, initialCont)
            );

        string textItemJson =
            $$"""{ "liveChatTextMessageRenderer": {{TextMessageTestData.SimpleTextMessage1()}} }""";
        string responseJson = UtilityTestData.WrapItemsInLiveChatResponse([textItemJson], nextCont);
        LiveChatResponse liveChatResponse = UtilityTestData.ReadResponse(responseJson);
        Assert.IsNotNull(liveChatResponse);

        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(fo =>
                        fo.Continuation == initialCont && fo.ApiKey == apiKey
                    ),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((liveChatResponse, responseJson));

        using CancellationTokenSource streamCts = new(
            TimeSpan.FromSeconds(DefaultTestTimeoutSeconds)
        );
        List<ChatItem> streamedItems = [];
        await foreach (
            ChatItem item in _service.StreamChatItemsAsync(
                liveId: liveId,
                cancellationToken: streamCts.Token
            )
        )
        {
            streamedItems.Add(item);
            if (streamedItems.Count >= 1)
            {
                break;
            }
        }

        Assert.AreEqual(1, streamedItems.Count);
        Assert.AreEqual("MSG_ID_SIMPLE_01", streamedItems[0].Id);
    }

    [TestMethod]
    public async Task StreamChatItemsAsync_PollFailsOnce_KeepsStreamingAndReportsRecovery()
    {
        const string LiveId = "StrRetry001";
        LiveChatResponse response = SetUpStream(LiveId, out string responseJson);
        _ = _mockYtHttpClient
            .SetupSequence(c =>
                c.GetLiveChatAsync(It.IsAny<FetchOptions>(), It.IsAny<CancellationToken>())
            )
            .ThrowsAsync(new HttpRequestException("connection reset"))
            .ReturnsAsync((response, responseJson));
        TaskCompletionSource<ChatRecoveredEventArgs> recovered = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _service.ChatRecovered += (_, e) => _ = recovered.TrySetResult(e);

        using CancellationTokenSource timeout = new(
            TimeSpan.FromSeconds(DefaultTestTimeoutSeconds)
        );
        ChatItem? received = null;
        await foreach (
            ChatItem item in _service.StreamChatItemsAsync(
                liveId: LiveId,
                cancellationToken: timeout.Token
            )
        )
        {
            received = item;
            ChatRecoveredEventArgs args = await WaitForTcsResult(recovered, "ChatRecovered");
            Assert.AreEqual(LiveId, args.LiveId);
            break;
        }

        Assert.AreEqual("MSG_ID_SIMPLE_01", received?.Id);
    }

    [TestMethod]
    public async Task StreamChatItemsAsync_PollTimesOut_KeepsStreaming()
    {
        const string LiveId = "StrTimeout1";
        LiveChatResponse response = SetUpStream(LiveId, out string responseJson);
        _ = _mockYtHttpClient
            .SetupSequence(c =>
                c.GetLiveChatAsync(It.IsAny<FetchOptions>(), It.IsAny<CancellationToken>())
            )
            .ThrowsAsync(new TaskCanceledException("timed out", new TimeoutException()))
            .ReturnsAsync((response, responseJson));

        using CancellationTokenSource timeout = new(
            TimeSpan.FromSeconds(DefaultTestTimeoutSeconds)
        );
        ChatItem? received = null;
        await foreach (
            ChatItem item in _service.StreamChatItemsAsync(
                liveId: LiveId,
                cancellationToken: timeout.Token
            )
        )
        {
            received = item;
            break;
        }

        Assert.AreEqual("MSG_ID_SIMPLE_01", received?.Id);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Start_ContinuousMonitorMode_ProbeFails_KeepsWatchingTheChannel(bool timesOut)
    {
        const string Handle = "@monitorfail";
        const string LiveId = "MonFail0001";
        _ytLiveChatOptions.EnableContinuousLivestreamMonitor = true;
        _ytLiveChatOptions.LiveCheckFrequency = 50;
        LiveChatResponse response = SetUpStream(LiveId, out string responseJson);
        Exception failure = timesOut
            ? new TaskCanceledException("timed out", new TimeoutException())
            : new HttpRequestException("no route to host");
        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetStreamsPageAsync(Handle, It.IsAny<string?>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync("<html></html>");
        _ = _mockYtHttpClient
            .SetupSequence(c =>
                c.GetOptionsAsync(Handle, null, null, It.IsAny<CancellationToken>())
            )
            .ThrowsAsync(failure)
            .ReturnsAsync(UtilityTestData.GetSampleLivePageHtml(LiveId, "key", "cv", "cont"));
        _ = _mockYtHttpClient
            .Setup(c => c.GetLiveChatAsync(It.IsAny<FetchOptions>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((response, responseJson));
        TaskCompletionSource<InitialPageLoadedEventArgs> loaded = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        int errors = 0;
        _service.ErrorOccurred += (_, _) => Interlocked.Increment(ref errors);
        _service.InitialPageLoaded += (_, e) => _ = loaded.TrySetResult(e);

        _service.Start(handle: Handle);

        InitialPageLoadedEventArgs page = await WaitForTcsResult(loaded, "InitialPageLoaded");
        Assert.AreEqual(LiveId, page.LiveId);
        Assert.AreEqual(1, Volatile.Read(ref errors));
    }

    [TestMethod]
    public async Task StreamRawActionsAsync_YieldsRawActionsWithParsedMapping()
    {
        string liveId = "StrmRaw0001";
        string apiKey = "apiKeyStreamRaw";
        string clientVersion = "cvStreamRaw";
        string initialCont = "initialContStreamRaw";
        string nextCont = "nextContStreamRaw";

        _ = _mockYtHttpClient
            .Setup(c => c.GetOptionsAsync(null, null, liveId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                UtilityTestData.GetSampleLivePageHtml(liveId, apiKey, clientVersion, initialCont)
            );

        string textItemJson =
            $$"""{ "liveChatTextMessageRenderer": {{TextMessageTestData.SimpleTextMessage1()}} }""";
        string addTextActionJson = $$"""
            {
              "addChatItemAction": {
                "item": {{textItemJson}},
                "clientId": "CLIENT_ID_STREAM_RAW_01"
              }
            }
            """;
        string removeActionJson = ActionTestData.RemoveChatItem();
        string responseJson = UtilityTestData.WrapActionsInLiveChatResponse(
            [addTextActionJson, removeActionJson],
            nextCont
        );
        LiveChatResponse liveChatResponse = UtilityTestData.ReadResponse(responseJson);
        Assert.IsNotNull(liveChatResponse);

        _ = _mockYtHttpClient
            .Setup(c =>
                c.GetLiveChatAsync(
                    It.Is<FetchOptions>(fo =>
                        fo.Continuation == initialCont && fo.ApiKey == apiKey
                    ),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((liveChatResponse, responseJson));

        using CancellationTokenSource streamCts = new(
            TimeSpan.FromSeconds(DefaultTestTimeoutSeconds)
        );
        List<RawActionReceivedEventArgs> streamedActions = [];
        await foreach (
            RawActionReceivedEventArgs action in _service.StreamRawActionsAsync(
                liveId: liveId,
                cancellationToken: streamCts.Token
            )
        )
        {
            streamedActions.Add(action);
            if (streamedActions.Count >= 2)
            {
                break;
            }
        }

        Assert.AreEqual(2, streamedActions.Count);
        Assert.IsNotNull(streamedActions[0].ParsedChatItem);
        Assert.AreEqual("MSG_ID_SIMPLE_01", streamedActions[0].ParsedChatItem!.Id);
        Assert.IsNull(streamedActions[1].ParsedChatItem);
    }

    // A watch page for the stream, and a poll response with one text message.
    private LiveChatResponse SetUpStream(string liveId, out string responseJson)
    {
        _ = _mockYtHttpClient
            .Setup(c => c.GetOptionsAsync(null, null, liveId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                UtilityTestData.GetSampleLivePageHtml(liveId, "apiKey", "clientVersion", "initial")
            );
        responseJson = UtilityTestData.WrapItemsInLiveChatResponse(
            [
                $$"""{ "liveChatTextMessageRenderer": {{TextMessageTestData.SimpleTextMessage1()}} }""",
            ],
            "next"
        );
        LiveChatResponse response = UtilityTestData.ReadResponse(responseJson);
        Assert.IsNotNull(response);
        return response;
    }
}
