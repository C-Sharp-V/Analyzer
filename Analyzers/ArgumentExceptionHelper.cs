namespace CSharpV.Analyzers;

using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;

/// <summary>
/// Recognizes <see cref="System.ArgumentException"/> and the types that derive from it.
/// </summary>
internal static class ArgumentExceptionHelper
{
    /// <summary>
    /// The metadata name of <see cref="System.ArgumentException"/>.
    /// </summary>
    public const string MetadataName = "System.ArgumentException";

    /// <summary>
    /// Gets the <see cref="System.ArgumentException"/> type of a compilation.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="argumentException">The type, if found.</param>
    /// <returns><see langword="true"/> if the compilation knows the type; otherwise, <see langword="false"/>.</returns>
    public static bool TryGetType(Compilation compilation, [NotNullWhen(true)] out INamedTypeSymbol? argumentException)
    {
        argumentException = compilation.GetTypeByMetadataName(MetadataName);
        return argumentException is not null;
    }
}
