namespace CSharpV.Analyzers;

using System.Diagnostics;
using Microsoft.CodeAnalysis;

/// <summary>
/// Represents a constraint that limits where a symbol is accessible: its own accessibility, or that of one of its containing types.
/// </summary>
/// <param name="Accessibility">The accessibility.</param>
/// <param name="Type">The type that the accessibility is relative to, or <see langword="null"/> for a type that is not nested.</param>
[DebuggerDisplay("{Accessibility} in {Type}")]
internal sealed record AccessConstraint(Accessibility Accessibility, INamedTypeSymbol? Type);
