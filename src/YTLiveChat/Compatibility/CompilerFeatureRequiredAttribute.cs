#if !NET
#pragma warning disable IDE0130 // The compiler looks for the attribute in this namespace.
namespace System.Runtime.CompilerServices;

#pragma warning restore IDE0130

/// <summary>Tells compilers which feature a member needs, on .NET Standard.</summary>
/// <param name="featureName">The feature.</param>
[AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = false)]
internal sealed class CompilerFeatureRequiredAttribute(string featureName) : Attribute
{
    /// <summary>Gets the feature.</summary>
    public string FeatureName { get; } = featureName;

    /// <summary>Gets a value indicating whether a compiler without the feature may use the member.</summary>
    public bool IsOptional { get; init; }
}
#endif
