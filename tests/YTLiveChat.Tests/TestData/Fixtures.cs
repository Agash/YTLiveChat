using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using YTLiveChat.Reading;
using YTLiveChat.Wire;

namespace YTLiveChat.Tests.TestData;

/// <summary>
/// Loads samples of YouTube's pages and answers and wraps parts of them. They have YouTube's shape, reduced to what the
/// library reads, and made-up contents; the tools project fetches the real ones.
/// </summary>
[SuppressMessage(
    "Design",
    "MA0045",
    Justification = "The samples are small files that the tests read before anything else runs."
)]
internal static class Fixtures
{
    /// <summary>Gets the time a test gives readers for entries without one of their own.</summary>
    public static DateTimeOffset Now { get; } = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

    public static byte[] Bytes(string name) => File.ReadAllBytes(PathOf(name));

    public static string Text(string name) => File.ReadAllText(PathOf(name));

    public static ChatAction Action(string json) =>
        Read(Encoding.UTF8.GetBytes(json), WireJson.Default.ChatAction);

    public static ChatResponse Response(string json) =>
        Read(Encoding.UTF8.GetBytes(json), WireJson.Default.ChatResponse);

    public static PlayerResponse Player(string name) =>
        Read(Bytes(name), WireJson.Default.PlayerResponse);

    public static MetadataResponse Metadata(string name) =>
        Read(Bytes(name), WireJson.Default.MetadataResponse);

    /// <summary>The action that adds an entry of a kind to the chat.</summary>
    public static string Adds(string renderer, string item) =>
        Adds($$"""{"{{renderer}}":{{item}} }""");

    public static string Adds(string container) =>
        $$"""{"addChatItemAction":{"item":{{container}} } }""";

    /// <summary>A plain text message with the given id.</summary>
    public static string Message(string id) =>
        Adds(
            "liveChatTextMessageRenderer",
            $$$"""
            {"id":"{{{id}}}","timestampUsec":"1776033641718643","authorExternalChannelId":"UCauthor",
            "authorName":{"simpleText":"@author"},"message":{"runs":[{"text":"hello"}]}}
            """
        );

    public static ChatItem? ChatItem(string action) => ChatItemReader.Read(Action(action), Now);

    public static ChatItem ChatItem(string renderer, string item)
    {
        ChatItem? read = ChatItem(Adds(renderer, item));
        Assert.IsNotNull(read);
        return read;
    }

    private static T Read<T>(byte[] json, JsonTypeInfo<T> type) =>
        JsonSerializer.Deserialize(json, type) ?? throw new JsonException("The sample is null.");

    private static string PathOf(string name) =>
        Path.Combine(AppContext.BaseDirectory, "TestData", "Samples", name);
}
