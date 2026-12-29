using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace YTLiveChat.Wire;

/// <summary>Reads and writes YouTube's JSON with generated code. 64-bit numbers come as strings, small ones as numbers.</summary>
[JsonSourceGenerationOptions(
    // Without the code that only makes writing faster; one small request is written.
    GenerationMode = JsonSourceGenerationMode.Metadata,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    NumberHandling = JsonNumberHandling.AllowReadingFromString,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    // A key twice is no reason to refuse an answer: it would cost every message in it, and what viewers write only
    // ever arrives as text, never as a key.
    AllowDuplicateProperties = true,
    // YouTube leaves out and empties fields as it likes, which must not cost the rest of an answer.
    RespectNullableAnnotations = false,
    RespectRequiredConstructorParameters = false
)]
[JsonSerializable(typeof(ChatAction))]
[JsonSerializable(typeof(ChatResponse))]
[JsonSerializable(typeof(MetadataResponse))]
[JsonSerializable(typeof(PlayerResponse))]
[JsonSerializable(typeof(WatchPageData))]
[JsonSerializable(typeof(ChannelPageData))]
[JsonSerializable(typeof(LockupViewModel))]
[JsonSerializable(typeof(VideoRenderer))]
[JsonSerializable(typeof(CreatorGoalEntity))]
[JsonSerializable(typeof(ReactionsEntity))]
[JsonSerializable(typeof(ReplyCountEntity))]
[JsonSerializable(typeof(LikeCountEntity))]
[JsonSerializable(typeof(InnertubeRequest))]
[SuppressMessage(
    "Maintainability",
    "CA1506:Avoid excessive class coupling",
    Justification = "The generated code knows every type of YouTube's answers."
)]
internal sealed partial class WireJson : JsonSerializerContext;
