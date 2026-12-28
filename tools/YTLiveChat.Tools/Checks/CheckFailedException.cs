using System.Diagnostics.CodeAnalysis;

namespace YTLiveChat.Tools.Checks;

/// <summary>YouTube or the library did not do what was expected.</summary>
[SuppressMessage(
    "Design",
    "CA1032:Implement standard exception constructors",
    Justification = "It is only thrown here, with what went wrong."
)]
internal sealed class CheckFailedException(string message) : Exception(message)
{
    public static void Expect([DoesNotReturnIf(false)] bool isRight, string otherwise)
    {
        if (!isRight)
        {
            throw new CheckFailedException(otherwise);
        }
    }
}
