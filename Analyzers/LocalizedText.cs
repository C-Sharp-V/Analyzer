namespace CSharpV.Analyzers;

using Microsoft.CodeAnalysis;

/// <summary>
/// Creates texts read from the resources of the analyzers, in the language in which they are displayed.
/// </summary>
internal static class LocalizedText
{
    /// <summary>
    /// Creates a text read from the resources.
    /// </summary>
    /// <param name="name">The name of the resource, such as <c>nameof(Resources.CSV1000Title)</c>.</param>
    /// <param name="formatArguments">The values that replace the format items of the resource, if any.</param>
    /// <returns>A text that reads the resource in the culture used to display it.</returns>
    public static LocalizableResourceString Create(string name, params string[] formatArguments)
        => new(name, Resources.ResourceManager, typeof(Resources), formatArguments);
}
