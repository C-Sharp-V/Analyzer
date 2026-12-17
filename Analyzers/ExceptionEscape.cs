namespace CSharpV.Analyzers;

using System.Linq;
using System.Threading;
using CSharpV.StrykerTools;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Decides whether an exception thrown at some point of a method can escape the method, according to the Exception Escape rules.
/// </summary>
internal static class ExceptionEscape
{
    /// <summary>
    /// Checks whether an exception thrown at some point can escape the function that contains it.
    /// </summary>
    /// <param name="models">The provider of semantic models.</param>
    /// <param name="point">The point where the exception is thrown.</param>
    /// <param name="exceptionType">The type of the exception.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see langword="true"/> if no <c>catch</c> clause stops the exception; otherwise, <see langword="false"/>.</returns>
    public static bool CanEscape(SemanticModelProvider models, SyntaxNode point, ITypeSymbol exceptionType, CancellationToken cancellationToken)
    {
        SemanticModel Model = models.GetModel(point.SyntaxTree);
        SyntaxNode Current = point;

        while (true)
        {
            // ! The point is always in a member, which is a function boundary, so the loop ends before the root of the tree.
            SyntaxNode Parent = Current.Parent!;
            if (IsFunctionBoundary(Parent))
                return true;

            // Only the clauses of a try statement whose try block contains the point are considered.
            if (Parent is TryStatementSyntax Try && Current == Try.Block && IsStopped(Model, Try, exceptionType, cancellationToken))
                return false;

            Current = Parent;
        }
    }

    /// <summary>
    /// Checks whether a node is the boundary of a function, beyond which a catch clause cannot stop an exception.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns><see langword="true"/> if the node is a member, a local function or an anonymous function; otherwise, <see langword="false"/>.</returns>
    public static bool IsFunctionBoundary(SyntaxNode node)
        => node is MemberDeclarationSyntax or LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax;

    private static bool IsStopped(SemanticModel model, TryStatementSyntax tryStatement, ITypeSymbol exceptionType, CancellationToken cancellationToken)
    {
        // The first clause that catches the exception handles it, unless it rethrows it.
        foreach (CatchClauseSyntax Catch in tryStatement.Catches)
            if (Catches(model, Catch, exceptionType, cancellationToken))
                return !Rethrows(model, Catch);

        return false;
    }

    // A clause with a filter, or that declares a type derived from the exception type, catches only some exceptions.
    private static bool Catches(SemanticModel model, CatchClauseSyntax catchClause, ITypeSymbol exceptionType, CancellationToken cancellationToken)
        => catchClause.Filter is null &&
           (catchClause.Declaration is null ||
            (model.GetTypeInfo(catchClause.Declaration.Type, cancellationToken).Type is ITypeSymbol CaughtType && TypeHelper.IsOrDerivesFrom(exceptionType, CaughtType)));

    // A throw expression runs if the statement that contains it does.
    private static bool Rethrows(SemanticModel model, CatchClauseSyntax catchClause)
        => catchClause.Block.DescendantNodes(node => !IsFunctionBoundary(node))
                            .Where(node => IsRethrow(catchClause, node))
                            .Select(node => node.AncestorsAndSelf().OfType<StatementSyntax>().FirstItem())
                            .Any(statement => model.AnalyzeControlFlow(statement).StartPointIsReachable);

    // A throw; statement rethrows the exception of the nearest clause, and an inner clause can throw the exception variable of an outer one.
    private static bool IsRethrow(CatchClauseSyntax catchClause, SyntaxNode node) => node switch
    {
        ThrowStatementSyntax { Expression: null } => node.FirstAncestorOrSelf<CatchClauseSyntax>() == catchClause,
        ThrowStatementSyntax { Expression: ExpressionSyntax Expression } => IsExceptionVariable(catchClause, Expression),
        ThrowExpressionSyntax Throw => IsExceptionVariable(catchClause, Throw.Expression),
        _ => false,
    };

    private static bool IsExceptionVariable(CatchClauseSyntax catchClause, ExpressionSyntax expression)
        => SyntaxHelper.Unwrap(expression) is IdentifierNameSyntax Name &&
           catchClause.Declaration is CatchDeclarationSyntax Declaration &&
           !Declaration.Identifier.ValueText.IsEmpty &&
           Name.Identifier.ValueText == Declaration.Identifier.ValueText;
}
