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

        // A line break in JSON is only ever between two values; one within a text is written as \n.
        IEnumerable<string> lines = actions.Select(static action =>
            action
                .GetRawText()
                .Replace("\r", string.Empty, StringComparison.Ordinal)
                .Replace("\n", string.Empty, StringComparison.Ordinal)
        );

        try
        {
            if (Path.GetDirectoryName(Path.GetFullPath(path)) is { } folder)
            {
                _ = Directory.CreateDirectory(folder);
            }

            await File.AppendAllLinesAsync(path, lines, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            session.Logger.RawLogFailed(exception, path);
        }
    }
}
