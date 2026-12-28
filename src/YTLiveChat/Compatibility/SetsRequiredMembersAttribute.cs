#if !NET
#pragma warning disable IDE0130 // The compiler looks for the attribute in this namespace.
namespace System.Diagnostics.CodeAnalysis;

#pragma warning restore IDE0130

/// <summary>Tells compilers that a constructor sets every required member, on .NET Standard.</summary>
[AttributeUsage(AttributeTargets.Constructor, Inherited = false)]
internal sealed class SetsRequiredMembersAttribute : Attribute;
#endif
