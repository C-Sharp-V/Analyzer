namespace CSharpV.Analyzers;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Reports documentation comments in which the tags that state the contract of a member are out of order (CSV2100).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ContractTagOrderAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [Descriptors.ContractTagsOutOfOrder];

    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is <see langword="null"/>.</exception>
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
            throw new ArgumentNullException(nameof(context));

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSyntaxTreeAction(AnalyzeSyntaxTree);
    }

    private static void AnalyzeSyntaxTree(SyntaxTreeAnalysisContext context)
    {
        ContractTagOrder Order = ContractTagOrder.Create(context.Options.AnalyzerConfigOptionsProvider.GetOptions(context.Tree));
        SyntaxNode Root = context.Tree.GetRoot(context.CancellationToken);

        foreach (MemberDeclarationSyntax Member in DocumentationComment.GetDocumentableMembers(Root))
            foreach (DocumentationCommentTriviaSyntax Comment in DocumentationComment.GetComments(Member))
                AnalyzeComment(context, Order, Comment);
    }

    private static void AnalyzeComment(SyntaxTreeAnalysisContext context, ContractTagOrder order, DocumentationCommentTriviaSyntax comment)
    {
        List<DocumentationTag> TagList = ContractTagOrder.GetOrderedTags(comment);

        for (int i = 1; i < TagList.Count; i++)
        {
            DocumentationTag Tag = TagList[i];
            int Position = order.GetPosition(Tag);

            if (TagList.Take(i).FirstOrDefault(previous => order.GetPosition(previous) > Position) is DocumentationTag LaterTag)
            {
                context.ReportDiagnostic(Diagnostic.Create(Descriptors.ContractTagsOutOfOrder, Tag.Name.GetLocation(), Tag.LocalName, LaterTag.LocalName));
                return;
            }
        }
    }
}
