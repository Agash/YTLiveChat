namespace YTLiveChat.Tools.Commands;

/// <summary>A stream on a channel's tab.</summary>
internal sealed record ChannelStream(LiveChatSource Channel, StreamInfo Stream)
{
    public override string ToString() => $"{Channel}  {Stream.Title}";
}
