namespace CSharpV.Analyzers;

using System;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Represents the analysis of a declaration and of its documentation comment.
/// </summary>
/// <param name="Node">The declaration.</param>
/// <param name="SemanticModel">The semantic model of the declaration.</param>
/// <param name="ReportDiagnostic">The action that reports a diagnostic.</param>
/// <param name="CancellationToken">The cancellation token.</param>
internal sealed record DeclarationContext(SyntaxNode Node, SemanticModel SemanticModel, Action<Diagnostic> ReportDiagnostic, CancellationToken CancellationToken)
{
    /// <summary>
    /// Analyzes a declaration and, if it is the implementation of a partial constructor, the definition of that constructor, for which Roslyn runs no syntax node action.
    /// </summary>
    /// <param name="context">The context of the syntax node action.</param>
    /// <param name="analyze">The action that analyzes a declaration.</param>
    public static void Analyze(SyntaxNodeAnalysisContext context, Action<DeclarationContext> analyze)
    {
        if (context.Node is ConstructorDeclarationSyntax Constructor &&
            Constructor.Modifiers.Any(SyntaxKind.PartialKeyword) &&
            context.SemanticModel.GetDeclaredSymbol(Constructor, context.CancellationToken) is IMethodSymbol Symbol)
        {
            // The definition is analyzed with its implementation, and not twice if a version of Roslyn runs the action on it.
            // PartialImplementationPart is not null only if an obsolete API of Roslyn is used.
            if (Symbol.PartialImplementationPart is not null)
                return;

            if (Symbol.PartialDefinitionPart is IMethodSymbol Definition)
                AnalyzeDefinition(context, Definition, analyze);
        }

        analyze(new DeclarationContext(context.Node, context.SemanticModel, context.ReportDiagnostic, context.CancellationToken));
    }

    private static void AnalyzeDefinition(SyntaxNodeAnalysisContext context, IMethodSymbol definition, Action<DeclarationContext> analyze)
    {
        SyntaxNode Node = definition.DeclaringSyntaxReferences[0].GetSyntax(context.CancellationToken);
        SemanticModel Model = new SemanticModelProvider(context.SemanticModel).GetModel(Node.SyntaxTree);

        analyze(new DeclarationContext(Node, Model, context.ReportDiagnostic, context.CancellationToken));
    }
}
