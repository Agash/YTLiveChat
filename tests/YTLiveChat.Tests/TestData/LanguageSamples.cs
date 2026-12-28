using System.Text.Json;

namespace YTLiveChat.Tests.TestData;

/// <summary>The words of one entry of the chat in every interface language of YouTube.</summary>
/// <param name="Id">The words in English.</param>
/// <param name="Languages">The words by language.</param>
internal sealed record LanguageSamples(
    string Id,
    IReadOnlyDictionary<string, JsonElement> Languages
)
{
    public JsonElement English => Languages["en"];

    /// <summary>The entries of a group in a file.</summary>
    public static IReadOnlyList<LanguageSamples> Load(string file, string group)
    {
        using var document = JsonDocument.Parse(Fixtures.Bytes(file));
        return
        [
            .. document
                .RootElement.GetProperty(group)
                .EnumerateObject()
                .Select(static item => new LanguageSamples(
                    item.Name,
                    item.Value.EnumerateObject()
                        .ToDictionary(l => l.Name, l => l.Value.Clone(), StringComparer.Ordinal)
                )),
        ];
    }

    /// <summary>Words as YouTube puts them into an entry: several runs, or one text.</summary>
    public static string Text(JsonElement words) =>
        words.ValueKind == JsonValueKind.Array
            ? $$"""{"runs":[{{string.Join(',', words.EnumerateArray().Select(static w => $$"""{"text":{{w.GetRawText()}}}"""))}}]}"""
            : $$"""{"simpleText":{{words.GetRawText()}}}""";

    /// <summary>Fails with every entry a check complains about, after making sure enough were checked.</summary>
    public static void Check(
        IReadOnlyList<LanguageSamples> samples,
        int atLeast,
        Func<LanguageSamples, string, JsonElement, string?> check
    )
    {
        List<string> failures = [];
        int count = 0;
        foreach (LanguageSamples sample in samples)
        {
            foreach ((string language, JsonElement item) in sample.Languages)
            {
                count++;
                if (check(sample, language, item) is { } failure)
                {
                    failures.Add($"{sample.Id} {language}: {failure}");
                }
            }
        }

        Assert.IsGreaterThanOrEqualTo(atLeast, count);
        Assert.IsEmpty(failures, string.Join('\n', failures));
    }
}
