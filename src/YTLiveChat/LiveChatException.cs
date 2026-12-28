using System.Diagnostics.CodeAnalysis;

namespace YTLiveChat;

/// <summary>A stream's chat cannot be opened; <see cref="Failure"/> tells why.</summary>
/// <param name="failure">Why.</param>
/// <param name="message">The explanation.</param>
/// <param name="videoId">The video, when it is known.</param>
/// <param name="innerException">What caused it.</param>
[SuppressMessage(
    "Design",
    "CA1032:Implement standard exception constructors",
    Justification = "A failure without its reason would be of no use."
)]
public sealed class LiveChatException(
    LiveChatFailure failure,
    string message,
    string? videoId = null,
    Exception? innerException = null
) : Exception(message, innerException)
{
    /// <summary>Gets the reason.</summary>
    public LiveChatFailure Failure { get; } = failure;

    /// <summary>Gets the video's id, when it is known.</summary>
    public string? VideoId { get; } = videoId;
}
