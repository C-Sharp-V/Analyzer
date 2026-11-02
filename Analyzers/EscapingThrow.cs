namespace CSharpV.Analyzers;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

/// <summary>
/// Represents a reachable <c>throw</c> statement or expression whose exception can escape the code that contains it.
/// </summary>
/// <param name="Operation">The <c>throw</c> operation.</param>
/// <param name="Type">The type of the exception.</param>
internal sealed record EscapingThrow(IThrowOperation Operation, ITypeSymbol Type)
{
    private const string OutOfMemoryExceptionName = "System.OutOfMemoryException";
    private const string StackOverflowExceptionName = "System.StackOverflowException";

    /// <summary>
    /// Gets the exception types that can be thrown in any circumstances, and are never checked: <see cref="OutOfMemoryException"/> and <see cref="StackOverflowException"/>.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <returns>The types that the compilation knows.</returns>
    public static List<INamedTypeSymbol> GetOutOfScopeTypes(Compilation compilation)
    {
        List<INamedTypeSymbol> TypeList = [];

        foreach (string Name in new[] { OutOfMemoryExceptionName, StackOverflowExceptionName })
            if (compilation.GetTypeByMetadataName(Name) is INamedTypeSymbol Type)
                TypeList.Add(Type);

        return TypeList;
    }

    /// <summary>
    /// Gets the first reachable <c>throw</c> statement or expression of each exception type that can escape documented code, in source order.
    /// </summary>
    /// <param name="models">The provider of semantic models.</param>
    /// <param name="code">The documented code.</param>
    /// <param name="exceptionType">The <see cref="Exception"/> type.</param>
    /// <param name="isIgnored">A function that tells whether the exceptions of a type are ignored.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The <c>throw</c> statements and expressions found, at most one per exception type.</returns>
    public static IEnumerable<EscapingThrow> GetFirstOfEachType(SemanticModelProvider models, DocumentedCode code, ITypeSymbol exceptionType, Func<ITypeSymbol, bool> isIgnored, CancellationToken cancellationToken)
    {
        HashSet<ITypeSymbol> FoundTypeSet = new(SymbolEqualityComparer.Default);

        foreach (IThrowOperation Throw in GetThrows(models, code, cancellationToken))
        {
            if (ThrownType.Get(Throw, models, exceptionType) is not ITypeSymbol Thrown ||
                isIgnored(Thrown) ||
                FoundTypeSet.Contains(Thrown) ||
                !ExceptionEscape.CanEscape(models, Throw.Syntax, Thrown, cancellationToken) ||
                !IsReachable(models, Throw.Syntax) ||
                !FoundTypeSet.Add(Thrown))
            {
                continue;
            }

            yield return new EscapingThrow(Throw, Thrown);
        }
    }

    private static IEnumerable<IThrowOperation> GetThrows(SemanticModelProvider models, DocumentedCode code, CancellationToken cancellationToken)
        => code.Roots.Select(root => models.GetModel(root.SyntaxTree).GetOperation(root, cancellationToken))
                     .OfType<IOperation>()
                     .SelectMany(OperationWalker.GetOperations)
                     .OfType<IThrowOperation>();

    // A throw that cannot be reached throws nothing. A throw expression outside a statement, such as in an initializer, runs whenever the code runs.
    private static bool IsReachable(SemanticModelProvider models, SyntaxNode node)
        => node.FirstAncestorOrSelf<StatementSyntax>() is not StatementSyntax Statement ||
           models.GetModel(Statement.SyntaxTree).AnalyzeControlFlow(Statement) is not ControlFlowAnalysis Analysis ||
           Analysis.StartPointIsReachable;
}
