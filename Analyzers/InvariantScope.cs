namespace CSharpV.Analyzers;

using System.Collections.Generic;
using System.Threading;
using Microsoft.CodeAnalysis;

/// <summary>
/// Represents the type that declares an invariant, and what is needed to examine the members that the invariant reads.
/// </summary>
/// <param name="type">The type that declares the invariant.</param>
/// <param name="models">The semantic models of the compilation where the invariant is bound.</param>
/// <param name="cancellationToken">The token that cancels the analysis.</param>
internal sealed class InvariantScope(INamedTypeSymbol type, SemanticModelProvider models, CancellationToken cancellationToken)
{
    private readonly HashSet<ISymbol> VisitedSet = new(SymbolEqualityComparer.Default);

    /// <summary>
    /// Gets the type that declares the invariant.
    /// </summary>
    public INamedTypeSymbol Type => type;

    /// <summary>
    /// Gets the token that cancels the analysis.
    /// </summary>
    public CancellationToken CancellationToken => cancellationToken;

    /// <summary>
    /// Marks a member whose body is examined, so that a member that uses itself is examined once.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true"/> if the member was not marked yet; otherwise, <see langword="false"/>.</returns>
    public bool TryVisit(ISymbol member) => VisitedSet.Add(member);

    /// <summary>
    /// Gets the operation of the body of a member.
    /// </summary>
    /// <param name="body">The expression body or the block.</param>
    /// <returns>The operation, or <see langword="null"/> if there is none.</returns>
    public IOperation? GetOperation(SyntaxNode body) => models.GetModel(body.SyntaxTree).GetOperation(body, cancellationToken);
}
