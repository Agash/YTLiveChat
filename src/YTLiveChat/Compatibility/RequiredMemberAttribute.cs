#if !NET
#pragma warning disable IDE0130 // The compiler looks for the attribute in this namespace.
namespace System.Runtime.CompilerServices;

#pragma warning restore IDE0130

/// <summary>Marks required members for the compiler on .NET Standard.</summary>
[AttributeUsage(
    AttributeTargets.Class | AttributeTargets.Field | AttributeTargets.Property,
    Inherited = false
)]
internal sealed class RequiredMemberAttribute : Attribute;
#endif
