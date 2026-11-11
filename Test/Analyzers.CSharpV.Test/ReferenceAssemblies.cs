namespace Microsoft.CodeAnalysis.Testing;

using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;

// Stands for the type of the testing library of Roslyn, so that the test files of the Roslyn host also compile in this project.
internal sealed record ReferenceAssemblies(ImmutableArray<MetadataReference> References)
{
    // The assemblies of the runtime that runs the tests.
    public static ReferenceAssemblies Default { get; } = new(CreateRuntimeReferences());

    private static ImmutableArray<MetadataReference> CreateRuntimeReferences()
    {
        string RuntimeDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location) ?? string.Empty;
        string TrustedAssemblies = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string ?? string.Empty;

        return [.. TrustedAssemblies.Split(Path.PathSeparator)
                                    .Where(path => string.Equals(Path.GetDirectoryName(path), RuntimeDirectory, StringComparison.OrdinalIgnoreCase))
                                    .Select(path => MetadataReference.CreateFromFile(path))];
    }

    internal static class NetStandard
    {
        public static ReferenceAssemblies NetStandard20 { get; } = new([MetadataReference.CreateFromFile(Path.Combine(AppContext.BaseDirectory, "References", "netstandard2.0", "netstandard.dll"))]);
    }
}
