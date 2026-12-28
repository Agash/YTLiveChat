using System.Globalization;

namespace YTLiveChat.Tools.Commands;

/// <summary>A command's arguments: values, and options in the form <c>--name value</c>.</summary>
internal sealed class Arguments
{
    private readonly Dictionary<string, string> _options = [with(StringComparer.Ordinal)];

    public Arguments(ReadOnlySpan<string> args)
    {
        List<string> values = [];
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i].StartsWith("--", StringComparison.Ordinal) && i + 1 < args.Length)
            {
                _options[args[i][2..]] = args[++i];
            }
            else
            {
                values.Add(args[i]);
            }
        }

        Values = values;
    }

    public IReadOnlyList<string> Values { get; }

    public string? Option(string name) => _options.GetValueOrDefault(name);

    public double Number(string name, double otherwise) =>
        Option(name) is { } text ? double.Parse(text, CultureInfo.InvariantCulture) : otherwise;

    /// <summary>The channels and videos named directly, or line by line in the file of <c>--list</c>.</summary>
    public IReadOnlyList<LiveChatSource> Sources(string? defaultList = null)
    {
        IEnumerable<string> names = Values;
        if ((Option("list") ?? (Values.Count == 0 ? defaultList : null)) is { } list)
        {
            string path = File.Exists(list)
                ? list
                : Path.Combine(AppContext.BaseDirectory, "Targets", list + ".txt");
            names = names.Concat(
                File.ReadLines(path)
                    .Select(static line => line.Split('#')[0].Trim())
                    .Where(static line => line.Length > 0)
            );
        }

        return [.. names.Select(LiveChatSource.Parse).Distinct()];
    }
}
