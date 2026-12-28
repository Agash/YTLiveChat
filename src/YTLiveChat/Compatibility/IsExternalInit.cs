#if !NET
#pragma warning disable IDE0130 // The compiler looks for the type in this namespace.
namespace System.Runtime.CompilerServices;

#pragma warning restore IDE0130

/// <summary>Lets the compiler write <see langword="init"/> accessors for .NET Standard.</summary>
internal static class IsExternalInit;
#endif
