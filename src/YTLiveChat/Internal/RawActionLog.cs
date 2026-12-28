using System.Text;
using System.Text.Json;

namespace YTLiveChat.Internal;

/// <summary>Appends the chat's changes to the file of <see cref="YTLiveChatOptions.RawActionLogPath"/>, one per line.</summary>
internal sealed class RawActionLog(SessionContext session)
{
    /// <summary>Writes the changes of an answer.</summary>
    public async Task WriteAsync(
        IReadOnlyList<JsonElement>? actions,
        CancellationToken cancellationToken
    )
    {
        if (session.Options.RawActionLogPath is not { } path || actions is not { Count: > 0 })
        {
            return;
        }

        StringBuilder lines = new();
        foreach (JsonElement action in actions)
        {
            _ = lines
                .Append(action.GetRawText().Replace("\n", string.Empty, StringComparison.Ordinal))
                .Append('\n');
        }

        try
        {
            if (Path.GetDirectoryName(Path.GetFullPath(path)) is { } folder)
            {
                _ = Directory.CreateDirectory(folder);
            }

            await File.AppendAllTextAsync(path, lines.ToString(), cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            session.Logger.RawLogFailed(exception, path);
        }
    }
}
