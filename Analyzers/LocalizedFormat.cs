namespace CSharpV.Analyzers;

using System;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;

/// <summary>
/// Represents a text read from the resources, whose format arguments can also be texts read from the resources, all in the language in which they are displayed.
/// </summary>
/// <param name="name">The name of the resource that contains the format.</param>
/// <param name="formatArguments">The values that replace the format items, either strings or <see cref="LocalizableString"/> instances.</param>
internal sealed class LocalizedFormat(string name, params object[] formatArguments) : LocalizableString
{
    private string Name => name;

    private object[] FormatArguments => formatArguments;

    /// <inheritdoc/>
    protected override string GetText(IFormatProvider? formatProvider)
    {
        string Format = Resources.ResourceManager.GetString(name, formatProvider as CultureInfo) ?? string.Empty;
        object[] ArgumentList = [.. formatArguments.Select(argument => argument is LocalizableString Text ? Text.ToString(formatProvider) : argument)];

        return string.Format(formatProvider, Format, ArgumentList);
    }

    /// <inheritdoc/>
    protected override bool AreEqual(object? other)
        => other is LocalizedFormat Other && Other.Name == name && Other.FormatArguments.SequenceEqual(formatArguments);

    /// <inheritdoc/>
    protected override int GetHash()
        => formatArguments.Aggregate(StringComparer.Ordinal.GetHashCode(name), (hash, argument) => unchecked((hash * 31) + argument.GetHashCode()));
}
