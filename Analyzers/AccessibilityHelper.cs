namespace CSharpV.Analyzers;

using Microsoft.CodeAnalysis;

/// <summary>
/// Compares the accessibility of symbols, taking the accessibility of their containing types into account.
/// </summary>
internal static class AccessibilityHelper
{
    /// <summary>
    /// Checks whether a symbol is at least as accessible as another symbol.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="other">The symbol to compare with.</param>
    /// <returns><see langword="true"/> if <paramref name="symbol"/> is accessible everywhere <paramref name="other"/> is; otherwise, <see langword="false"/>.</returns>
    public static bool IsAtLeastAsAccessible(ISymbol symbol, ISymbol other)
        => IsAtLeastAsAccessible(GetEffectiveAccessibility(symbol), GetEffectiveAccessibility(other));

    /// <summary>
    /// Gets the accessibility of a symbol, restricted by the accessibility of its containing types.
    /// </summary>
    /// <param name="symbol">The symbol.</param>
    /// <returns>The effective accessibility of the symbol.</returns>
    public static Accessibility GetEffectiveAccessibility(ISymbol symbol)
    {
        Accessibility Result = symbol.DeclaredAccessibility;

        for (INamedTypeSymbol? Container = symbol.ContainingType; Container is not null; Container = Container.ContainingType)
            Result = Restrict(Result, Container.DeclaredAccessibility);

        return Result;
    }

    private static bool IsAtLeastAsAccessible(Accessibility first, Accessibility second)
        => first == second ||
           first == Accessibility.Public ||
           second == Accessibility.Private ||
           (first == Accessibility.ProtectedOrInternal && second != Accessibility.Public) ||
           (second == Accessibility.ProtectedAndInternal && first != Accessibility.Private);

    private static Accessibility Restrict(Accessibility first, Accessibility second)
    {
        if (IsAtLeastAsAccessible(first, second))
            return second;

        if (IsAtLeastAsAccessible(second, first))
            return first;

        // Only protected and internal are not comparable, and a member that is both is visible to derived types of the same assembly.
        return Accessibility.ProtectedAndInternal;
    }
}
