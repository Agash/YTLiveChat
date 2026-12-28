namespace YTLiveChat;

/// <summary>
/// The stream is over and its owner sends the viewers on to another one: "Don't miss out! People are going to watch
/// something from @handle".
/// </summary>
public sealed record RedirectBannerItem : BannerItem
{
    /// <summary>Gets the handle of the other channel; empty when YouTube does not name it.</summary>
    public required string ChannelHandle { get; init; }

    /// <summary>Gets the id of the stream the viewers go to; read it with <see cref="LiveChatSource.FromVideoId"/>.</summary>
    public required string VideoId { get; init; }

    /// <summary>Gets the other channel's profile picture.</summary>
    public ChatImage? ChannelPhoto { get; init; }

    /// <summary>Gets YouTube's sentence.</summary>
    public required IReadOnlyList<MessagePart> Message { get; init; }
}
