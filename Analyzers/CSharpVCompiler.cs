namespace CSharpV.Analyzers;

using System;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Recognizes the C#V compiler.
/// </summary>
internal static class CSharpVCompiler
{
    /// <summary>
    /// The name of the global analyzer option that the C#V toolchain sets to <c>true</c>.
    /// </summary>
    public const string PropertyName = "build_property.build_with_csharpv";

    /// <summary>
    /// Checks whether the analyzer runs with the C#V compiler.
    /// </summary>
    /// <param name="options">The analyzer options.</param>
    /// <returns><see langword="true"/> if the compiler is the C#V compiler; otherwise, <see langword="false"/>.</returns>
    public static bool IsRunning(AnalyzerOptions options)
        => options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue(PropertyName, out string? Value) &&
           string.Equals(Value, "true", StringComparison.OrdinalIgnoreCase);
}
