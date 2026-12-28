using Microsoft.Extensions.Logging;

namespace YTLiveChat.Internal;

/// <summary>The library's log messages.</summary>
internal static partial class Log
{
    [LoggerMessage(1, LogLevel.Information, "Reading the chat of {Source}.")]
    public static partial void SessionStarted(this ILogger logger, LiveChatSource source);

    [LoggerMessage(2, LogLevel.Information, "The chat of {Source} is no longer read: {Reason}.")]
    public static partial void SessionStopped(
        this ILogger logger,
        Exception? exception,
        LiveChatSource source,
        ChatStopReason reason
    );

    [LoggerMessage(
        3,
        LogLevel.Information,
        "Found the chat of video {VideoId} (live: {IsBroadcasting})."
    )]
    public static partial void ChatFound(this ILogger logger, string videoId, bool isBroadcasting);

    [LoggerMessage(
        4,
        LogLevel.Information,
        "{Source} has no stream to read: {Reason} Waiting for the next one."
    )]
    public static partial void Waiting(this ILogger logger, LiveChatSource source, string reason);

    [LoggerMessage(
        5,
        LogLevel.Warning,
        "Looking for a stream of {Source} failed {Attempt} times. Trying again in {Delay}."
    )]
    public static partial void SearchFailed(
        this ILogger logger,
        Exception exception,
        LiveChatSource source,
        int attempt,
        TimeSpan delay
    );

    [LoggerMessage(
        6,
        LogLevel.Warning,
        "Reading the chat of {VideoId} failed {Attempt} times. Trying again in {Delay}."
    )]
    public static partial void ReadFailed(
        this ILogger logger,
        Exception exception,
        string videoId,
        int attempt,
        TimeSpan delay
    );

    [LoggerMessage(
        7,
        LogLevel.Warning,
        "The chat of {VideoId} cannot be read any more; opening the stream again."
    )]
    public static partial void Reopening(this ILogger logger, Exception exception, string videoId);

    [LoggerMessage(
        8,
        LogLevel.Information,
        "The chat of video {VideoId} cannot be read: {Failure}."
    )]
    public static partial void Inaccessible(
        this ILogger logger,
        string videoId,
        LiveChatFailure failure
    );

    [LoggerMessage(
        9,
        LogLevel.Debug,
        "Reading every message of {VideoId} instead of the top chat."
    )]
    public static partial void ReadsAllMessages(this ILogger logger, string videoId);

    [LoggerMessage(
        10,
        LogLevel.Warning,
        "A change of the chat of {VideoId} could not be read and is left out."
    )]
    public static partial void ActionUnreadable(
        this ILogger logger,
        Exception exception,
        string videoId
    );

    [LoggerMessage(
        11,
        LogLevel.Warning,
        "The state beside the chat of {VideoId} could not be read ({PayloadType})."
    )]
    public static partial void EntityUnreadable(
        this ILogger logger,
        Exception exception,
        string videoId,
        string payloadType
    );

    [LoggerMessage(
        12,
        LogLevel.Warning,
        "Whether {VideoId} is live could not be read; it is checked again."
    )]
    public static partial void LiveStateUnreadable(
        this ILogger logger,
        Exception exception,
        string videoId
    );

    [LoggerMessage(
        13,
        LogLevel.Warning,
        "The metadata of {VideoId} could not be read; it is asked for again."
    )]
    public static partial void MetadataUnreadable(
        this ILogger logger,
        Exception exception,
        string videoId
    );

    [LoggerMessage(
        14,
        LogLevel.Warning,
        "The streams tab of {Source} could not be read; trying its live page."
    )]
    public static partial void StreamsUnreadable(
        this ILogger logger,
        Exception exception,
        LiveChatSource source
    );

    [LoggerMessage(15, LogLevel.Warning, "The chat's changes could not be written to {Path}.")]
    public static partial void RawLogFailed(this ILogger logger, Exception exception, string path);

    [LoggerMessage(16, LogLevel.Error, "A handler of {EventArguments} threw.")]
    public static partial void HandlerFailed(
        this ILogger logger,
        Exception exception,
        string eventArguments
    );
}
