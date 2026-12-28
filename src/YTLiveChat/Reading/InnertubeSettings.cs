namespace YTLiveChat.Reading;

/// <summary>What YouTube's requests need to name, from the page they belong to.</summary>
/// <param name="ApiKey">The key of YouTube's own web client; the page of a stream has it.</param>
/// <param name="ClientVersion">The web client's version.</param>
internal sealed record InnertubeSettings(string? ApiKey, string ClientVersion)
{
    /// <summary>Gets the settings for a request without a page before it; YouTube answered it without a key on 2026-12-28.</summary>
    public static InnertubeSettings WithoutPage { get; } = new(ApiKey: null, "2.20261220.01.00");
}
