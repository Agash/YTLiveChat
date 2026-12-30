using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using YTLiveChat.Wire;

namespace YTLiveChat.Tools.Commands;

/// <summary>
/// Follows every key of recorded answers through the library's types and lists the ones they leave out, with how often
/// each came and a sample. What the record command writes is read, and the lines of a raw action log.
/// </summary>
[SuppressMessage("Usage", "MA0076", Justification = "The program runs with the invariant culture.")]
internal static class GapsCommand
{
    private const int SampleLength = 140;

    // Tracking, menus and texts for screen readers that surround everything.
    private static readonly HashSet<string> _ignored =
    [
        with(StringComparer.Ordinal),
        "accessibility",
        "accessibilityData",
        "clickTrackingParams",
        "commandMetadata",
        "contextMenuAccessibility",
        "contextMenuEndpoint",
        "loggingDirectives",
        "responseContext",
        "rendererContext",
        "trackingParams",
    ];

    public static async Task<int> RunAsync(Arguments arguments, CancellationToken cancellationToken)
    {
        Dictionary<string, (int Count, string Sample)> gaps = [with(StringComparer.Ordinal)];
        foreach (string path in arguments.Values)
        {
            await foreach (
                string line in File.ReadLinesAsync(path, cancellationToken).ConfigureAwait(false)
            )
            {
                (string endpoint, string json) = line.Split('\t', 2) is [var name, var body]
                    ? (name, body)
                    : ("action", line);
                using var document = JsonDocument.Parse(json);
                JsonTypeInfo type = endpoint switch
                {
                    "player" => WireJson.Default.PlayerResponse,
                    "updated_metadata" => WireJson.Default.MetadataResponse,
                    "action" => WireJson.Default.ChatAction,
                    _ => WireJson.Default.ChatResponse,
                };
                Walk(document.RootElement, type, endpoint, gaps);
            }
        }

        foreach (
            (string path, (int count, string sample)) in gaps.OrderBy(
                static g => g.Key,
                StringComparer.Ordinal
            )
        )
        {
            Console.WriteLine($"{count, 7}  {path}  {sample}");
        }

        return 0;
    }

    private static void Walk(
        JsonElement element,
        JsonTypeInfo type,
        string path,
        Dictionary<string, (int Count, string Sample)> gaps
    )
    {
        if (element.ValueKind == JsonValueKind.Array && type.ElementType is { } itemType)
        {
            // The actions are kept raw and read one by one.
            JsonTypeInfo item =
                itemType == typeof(JsonElement)
                    ? WireJson.Default.ChatAction
                    : WireJson.Default.Options.GetTypeInfo(itemType);
            foreach (JsonElement entry in element.EnumerateArray())
            {
                Walk(entry, item, path + "[]", gaps);
            }
        }
        else if (element.ValueKind == JsonValueKind.Object && type.Kind == JsonTypeInfoKind.Object)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                if (_ignored.Contains(property.Name))
                {
                    continue;
                }

                string at = $"{path}.{property.Name}";
                if (type.Properties.FirstOrDefault(p => p.Name == property.Name) is { } known)
                {
                    Walk(
                        property.Value,
                        WireJson.Default.Options.GetTypeInfo(known.PropertyType),
                        at,
                        gaps
                    );
                }
                else
                {
                    string text = property.Value.GetRawText();
                    (int count, string sample) = gaps.GetValueOrDefault(
                        at,
                        (0, text.Length > SampleLength ? text[..SampleLength] : text)
                    );
                    gaps[at] = (count + 1, sample);
                }
            }
        }
    }
}
