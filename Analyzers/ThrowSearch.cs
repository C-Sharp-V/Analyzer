namespace CSharpV.Analyzers;

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using CSharpV.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Searches the code of a method for something that can throw a documented exception and let it escape.
/// </summary>
/// <param name="models">The provider of semantic models.</param>
/// <param name="types">The types the search needs.</param>
/// <param name="documentedType">The documented exception type.</param>
/// <param name="cancellationToken">The cancellation token.</param>
internal sealed partial class ThrowSearch(SemanticModelProvider models, KnownTypes types, ITypeSymbol documentedType, CancellationToken cancellationToken)
{
    /// <summary>
    /// The depth of calls to private members beyond which they are treated as not throwing.
    /// </summary>
    public const int MaxDepth = 64;

    private readonly HashSet<IMethodSymbol> VisitedSet = new(SymbolEqualityComparer.Default);

    /// <summary>
    /// Checks whether documented code can throw the documented exception.
    /// </summary>
    /// <param name="code">The documented code.</param>
    /// <returns><see langword="true"/> if the code can throw the exception; otherwise, <see langword="false"/>.</returns>
    public bool CanThrow(DocumentedCode code)
        => (code.ImplicitBaseConstructor is not null && CanCallThrow(code.ImplicitBaseConstructor, depth: 0)) ||
           CanThrow(code.Roots, depth: 0);

    private bool CanThrow(IEnumerable<SyntaxNode> roots, int depth)
    {
        foreach (SyntaxNode Root in roots)
        {
            // ! Each root binds to an operation, an invalid one if the code has errors.
            IOperation Operation = models.GetModel(Root.SyntaxTree).GetOperation(Root, cancellationToken)!;
            if (CanThrow(Operation, depth))
                return true;
        }

        return false;
    }

    private bool CanThrow(IOperation root, int depth)
    {
        foreach (IOperation Operation in OperationWalker.GetOperations(root))
        {
            foreach (ITypeSymbol Type in GetThrownTypes(Operation))
                if (TypeHelper.AreRelated(Type, documentedType) && CanEscape(Operation, Type))
                    return true;

            foreach (IMethodSymbol? Method in GetCalledMethods(Operation))
                if (CanEscape(Operation, documentedType) && CanCallThrow(Method, depth))
                    return true;
        }

        return false;
    }

    private bool CanEscape(IOperation operation, ITypeSymbol type)
        => ExceptionEscape.CanEscape(models, operation.Syntax, type, cancellationToken);

    private bool CanCallThrow(IMethodSymbol? method, int depth)
    {
        // A call with no known target, such as a delegate invocation, can throw anything.
        if (method is null)
            return true;

        IMethodSymbol Target = (method.ReducedFrom ?? method).OriginalDefinition;

        return IsPrivate(Target)
            ? CanPrivateMemberThrow(Target, depth)
            : CanOtherMemberThrow(Target);
    }

    private static bool IsPrivate(IMethodSymbol method)
        => method.MethodKind is MethodKind.LocalFunction or MethodKind.AnonymousFunction || method.DeclaredAccessibility == Accessibility.Private;

    private bool CanOtherMemberThrow(IMethodSymbol method)
    {
        // The constructor of object does nothing. The catalog does not describe it, and a constructor of a class that derives directly from object calls it implicitly.
        if (IsObjectConstructor(method))
            return false;

        // A member that the catalog does not fully describe could throw the exception.
        if (!ContractLookup.TryGetExceptions(models.Compilation, method, out ImmutableArray<FullTypeName> ExceptionList))
            return true;

        foreach (FullTypeName Name in ExceptionList)
        {
            // An exception type that the compilation doesn't know cannot be compared, so it could be the documented one.
            if (models.Compilation.GetTypeByMetadataName($"{Name.Namespace}.{Name.TypeName}") is not INamedTypeSymbol Type ||
                TypeHelper.AreRelated(Type, documentedType))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsObjectConstructor(IMethodSymbol method)
        => method.MethodKind == MethodKind.Constructor && method.ContainingType.SpecialType == SpecialType.System_Object;

    private bool CanPrivateMemberThrow(IMethodSymbol method, int depth)
    {
        // A member already encountered, or beyond the maximum depth, is treated as not throwing.
        if (depth >= MaxDepth || !VisitedSet.Add(method))
            return false;

        List<SyntaxNode> RootList = [];

        foreach (SyntaxReference Reference in method.DeclaringSyntaxReferences)
        {
            SyntaxNode Declaration = Reference.GetSyntax(cancellationToken);

            if (GetBodyRoot(method, Declaration) is SyntaxNode Root)
                RootList.Add(Root);
            else if (method.IsExtern)
                return true;
        }

        return CanThrow(RootList, depth + 1);
    }

    private SyntaxNode? GetBodyRoot(IMethodSymbol method, SyntaxNode declaration)
    {
        return declaration is BaseMethodDeclarationSyntax { Body: null, ExpressionBody: null } ? method.PartialImplementationPart is IMethodSymbol Implementation ? Implementation.DeclaringSyntaxReferences.First().GetSyntax(cancellationToken) : null :
               declaration is BaseMethodDeclarationSyntax or ArrowExpressionClauseSyntax ? declaration :
               declaration is AccessorDeclarationSyntax { Body: null, ExpressionBody: null } ? null :
               declaration is LocalFunctionStatementSyntax LocalFunction ? (SyntaxNode?)LocalFunction.Body ?? LocalFunction.ExpressionBody :
               declaration;
    }
}
