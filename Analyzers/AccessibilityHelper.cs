namespace CSharpV.Analyzers;

using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

/// <summary>
/// Compares the accessibility of symbols.
/// </summary>
internal static class AccessibilityHelper
{
    /// <summary>
    /// Checks whether a symbol is at least as accessible as another symbol.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="other">The symbol to compare with. An explicit interface implementation has the accessibility of the member it implements, restricted by that of its containing type.</param>
    /// <returns><see langword="true"/> if <paramref name="symbol"/> is accessible everywhere <paramref name="other"/> is; otherwise, <see langword="false"/>.</returns>
    public static bool IsAtLeastAsAccessible(ISymbol symbol, ISymbol other)
    {
        List<AccessConstraint> OtherList = GetConstraints(other);

        return GetConstraints(symbol).TrueForAll(constraint => IsImplied(constraint, OtherList)) &&
               (!IsFileLocal(symbol) || IsFileLocal(other) || OtherList.Exists(IsPrivateInOneFile));
    }

    /// <summary>
    /// Checks whether the private members of a type are accessible everywhere a symbol is.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="other">The symbol to compare with.</param>
    /// <returns><see langword="true"/> if the private members of <paramref name="type"/> are accessible everywhere <paramref name="other"/> is; otherwise, <see langword="false"/>.</returns>
    public static bool ArePrivateMembersAccessible(INamedTypeSymbol type, ISymbol other)
        => IsImplied(new AccessConstraint(Accessibility.Private, GetScope(type)), GetConstraints(other));

    private static List<AccessConstraint> GetConstraints(ISymbol symbol)
    {
        List<AccessConstraint> ConstraintList = [];

        for (ISymbol? Current = symbol; Current is not null; Current = Current.ContainingType)
        {
            // C# declares an explicit implementation as private, but any client of the interface can call it.
            if (Current is IMethodSymbol { ExplicitInterfaceImplementations: [IMethodSymbol ImplementedMethod, ..] })
                ConstraintList.AddRange(GetConstraints(ImplementedMethod));
            else
                ConstraintList.Add(new AccessConstraint(Current.DeclaredAccessibility, GetScope(Current.ContainingType)));
        }

        return ConstraintList;
    }

    // The private members of an extension block are accessible in the static class that contains it.
    private static INamedTypeSymbol? GetScope(INamedTypeSymbol? type)
        => type is { TypeKind: TypeKind.Extension } ? type.ContainingType : type?.OriginalDefinition;

    // Checks whether all the places that a list of constraints allows are allowed by another constraint.
    private static bool IsImplied(AccessConstraint constraint, List<AccessConstraint> otherList) => constraint.Accessibility switch
    {
        Accessibility.Private => otherList.Exists(other => other.Accessibility == Accessibility.Private && GetContainers(other.Type).Any(container => IsSame(container, constraint.Type))),
        Accessibility.Protected => IsProtectedImplied(constraint, otherList),
        Accessibility.Internal => IsInternalImplied(otherList),
        Accessibility.ProtectedAndInternal => IsProtectedImplied(constraint, otherList) && IsInternalImplied(otherList),
        Accessibility.ProtectedOrInternal => IsProtectedImplied(constraint, otherList) ||
                                             IsInternalImplied(otherList) ||
                                             otherList.Exists(other => other.Accessibility == Accessibility.ProtectedOrInternal && DerivesFrom(other.Type, constraint.Type)),

        // Stryker disable once Logical : no member or type that reaches this method has NotApplicable, which is named with the discard only to make the switch complete.
        Accessibility.NotApplicable or Accessibility.Public or _ => true,
    };

    private static bool IsInternalImplied(List<AccessConstraint> otherList)
        => otherList.Exists(other => other.Accessibility is Accessibility.Private or Accessibility.Internal or Accessibility.ProtectedAndInternal);

    // A protected member is accessible in the types nested in a derived type too, but not in the types that derive from them.
    private static bool IsProtectedImplied(AccessConstraint constraint, List<AccessConstraint> otherList)
        => otherList.Exists(other => (other.Accessibility is Accessibility.Protected or Accessibility.ProtectedAndInternal && DerivesFrom(other.Type, constraint.Type)) ||
                                     (other.Accessibility == Accessibility.Private && GetContainers(other.Type).Any(container => DerivesFrom(container, constraint.Type))));

    private static IEnumerable<INamedTypeSymbol> GetContainers(INamedTypeSymbol? type)
    {
        for (INamedTypeSymbol? Current = type; Current is not null; Current = Current.ContainingType)
            yield return Current;
    }

    private static bool DerivesFrom(INamedTypeSymbol? type, INamedTypeSymbol? baseType)
    {
        for (INamedTypeSymbol? Current = type; Current is not null; Current = Current.BaseType)
            if (IsSame(Current, baseType))
                return true;

        return type is not null && type.AllInterfaces.Any(item => IsSame(item, baseType));
    }

    // A condition is bound in a copy of the compilation, whose symbols are never equal to those of the original, so types are compared by their identifier.
    private static bool IsSame(INamedTypeSymbol? type, INamedTypeSymbol? other)
        => type is not null && other is not null && type.OriginalDefinition.GetDocumentationCommentId() == other.OriginalDefinition.GetDocumentationCommentId();

    private static bool IsFileLocal(ISymbol symbol)
        => GetContainers(symbol as INamedTypeSymbol ?? symbol.ContainingType).Any(type => type.IsFileLocal);

    // The parts of a partial type can be in several files.
    private static bool IsPrivateInOneFile(AccessConstraint constraint)
        => constraint is { Accessibility: Accessibility.Private, Type: INamedTypeSymbol Type } &&
           Type.DeclaringSyntaxReferences.Select(reference => reference.SyntaxTree).Distinct().Count() == 1;
}
