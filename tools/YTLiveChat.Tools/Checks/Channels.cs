using YTLiveChat.Tools.Commands;

namespace YTLiveChat.Tools.Checks;

/// <summary>What the channels of the list stream right now.</summary>
internal sealed class Channels(IReadOnlyList<LiveChatSource> sources)
{
    public IReadOnlyList<LiveChatSource> Sources => sources;

    public IReadOnlyList<ChannelStream> Streams { get; private set; } = [];

    /// <summary>Gets the live streams, those with the most viewers first.</summary>
    public IEnumerable<ChannelStream> Live =>
        Streams.Where(static s => s.Stream.Status == StreamStatus.Live);

    public async Task ReadAsync(CancellationToken cancellationToken) =>
        Streams = await ScheduleCommand.ReadAsync(sources, cancellationToken).ConfigureAwait(false);

    public ChannelStream One(Func<ChannelStream, bool> matches) =>
        Streams.FirstOrDefault(matches)
        ?? throw new CheckFailedException("no such stream right now");
}
