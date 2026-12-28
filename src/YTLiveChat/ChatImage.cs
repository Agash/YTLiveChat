namespace YTLiveChat;

/// <summary>An image on YouTube's servers, in the largest size it names.</summary>
public sealed record ChatImage
{
    /// <summary>Gets the image's address.</summary>
    public required Uri Url { get; init; }

    /// <summary>Gets the description of the image, when there is one.</summary>
    public string? Alt { get; init; }
}
