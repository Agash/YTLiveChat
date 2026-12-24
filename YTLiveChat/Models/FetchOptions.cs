namespace YTLiveChat.Models;

/// <summary>
/// Represents options for fetching live chat data.
/// </summary>
public record FetchOptions
{
    /// <summary>
    /// The ID of the live stream.
    /// </summary>
    public required string LiveId { get; set; }

    /// <summary>
    /// The API key for authentication.
    /// </summary>
    public required string ApiKey { get; set; }

    /// <summary>
    /// The client version to be used in the request.
    /// </summary>
    public required string ClientVersion { get; set; }

    /// <summary>
    /// The continuation token for pagination.
    /// </summary>
    public required string Continuation { get; set; }

    /// <summary>
    /// The id of the channel the stream is on; null when the page does not name it.
    /// </summary>
    public string? ChannelId { get; set; }

    /// <summary>
    /// Whether the page the options came from showed the stream broadcasting (not a waiting room or a replay).
    /// </summary>
    public bool IsBroadcasting { get; set; }
}
