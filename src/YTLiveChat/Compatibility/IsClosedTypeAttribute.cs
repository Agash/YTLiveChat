#if !NET11_0_OR_GREATER
#pragma warning disable IDE0130 // The compiler looks for the attribute in this namespace.
namespace System.Runtime.CompilerServices;

#pragma warning restore IDE0130

/// <summary>Marks a closed type for the compiler. .NET 11 brings its own.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
internal sealed class IsClosedTypeAttribute : Attribute;
#endif
