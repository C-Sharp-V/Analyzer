namespace CSharpV.Analyzers;

using System.Linq;
using Microsoft.CodeAnalysis;

/// <summary>
/// Compares types along their inheritance chain.
/// </summary>
internal static class TypeHelper
{
    /// <summary>
    /// Checks whether a type is another type or derives from it.
    /// </summary>
    /// <param name="type">The type to check.</param>
    /// <param name="baseType">The base type.</param>
    /// <returns><see langword="true"/> if <paramref name="type"/> is or derives from <paramref name="baseType"/>; otherwise, <see langword="false"/>.</returns>
    public static bool IsOrDerivesFrom(ITypeSymbol type, ITypeSymbol baseType)
    {
        for (ITypeSymbol? Current = type; Current is not null; Current = Current.BaseType)
            if (SymbolEqualityComparer.Default.Equals(Current.OriginalDefinition, baseType.OriginalDefinition))
                return true;

        return false;
    }

    /// <summary>
    /// Checks whether one of two types is or derives from the other.
    /// </summary>
    /// <param name="first">The first type.</param>
    /// <param name="second">The second type.</param>
    /// <returns><see langword="true"/> if the types are on the same inheritance chain; otherwise, <see langword="false"/>.</returns>
    public static bool AreRelated(ITypeSymbol first, ITypeSymbol second)
        => IsOrDerivesFrom(first, second) || IsOrDerivesFrom(second, first);

    /// <summary>
    /// Gets the class that a thrown type stands for: the type itself, or the effective base class of a type parameter.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="exceptionType">The <see cref="System.Exception"/> type, used when a type parameter has no class constraint.</param>
    /// <returns>The class.</returns>
    public static ITypeSymbol GetEffectiveClass(ITypeSymbol type, ITypeSymbol exceptionType)
    {
        if (type is not ITypeParameterSymbol TypeParameter)
            return type;

        ITypeSymbol? Constraint = TypeParameter.ConstraintTypes.FirstOrDefault(constraint => constraint.TypeKind is TypeKind.Class or TypeKind.TypeParameter);

        return Constraint is null ? exceptionType : GetEffectiveClass(Constraint, exceptionType);
    }
}
