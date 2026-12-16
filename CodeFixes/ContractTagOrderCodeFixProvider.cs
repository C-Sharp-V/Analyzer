namespace CSharpV.CodeFixes;

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CSharpV.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

/// <summary>
/// Reorders the tags that state the contract of a member in its documentation comment (CSV2100).
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ContractTagOrderCodeFixProvider))]
[Shared]
public sealed class ContractTagOrderCodeFixProvider : CodeFixProvider
{
    private const string SingleLinePrefix = "///";
    private const string MultiLinePrefix = "*";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [Descriptors.ContractTagsOutOfOrder.Id];

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        Document Document = context.Document;

        // ! A C# document always has a syntax tree.
        SyntaxNode Root = (await Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false))!;

        SourceText Text = await Document.GetTextAsync(context.CancellationToken).ConfigureAwait(false);
        ContractTagOrder Order = ContractTagOrder.Create(Document.Project.AnalyzerOptions.AnalyzerConfigOptionsProvider.GetOptions(Root.SyntaxTree));

        foreach (Diagnostic Diagnostic in context.Diagnostics)
        {
            SyntaxNode Node = Root.FindNode(Diagnostic.Location.SourceSpan, findInsideTrivia: true);

            // ! The diagnostic is reported on the name of a tag in a documentation comment.
            DocumentationCommentTriviaSyntax Comment = Node.FirstAncestorOrSelf<DocumentationCommentTriviaSyntax>()!;

            // ! The analyzer only reports tags of documentation comments on members.
            MemberDeclarationSyntax Member = Comment.ParentTrivia.Token.Parent!.FirstAncestorOrSelf<MemberDeclarationSyntax>()!;

            List<DocumentationTag> TagList = ContractTagOrder.GetOrderedTags(Member);

            // Moving a tag from a documentation comment to another is left to the developer.
            if (!TagList.All(tag => Comment.Content.Contains(tag.Node)) || !TagList.All(tag => HasOwnLines(tag.Node, Comment, Text)))
                continue;

            CodeAction Action = CodeAction.Create(
                Resources.ContractTagOrderTitle,
                cancellationToken => ReorderTagsAsync(Document, TagList, Order, cancellationToken),
                equivalenceKey: nameof(ContractTagOrderCodeFixProvider));

            context.RegisterCodeFix(Action, Diagnostic);
        }
    }

    // An element without its end tag extends to the end of the comment, so it cannot be moved.
    private static bool HasOwnLines(XmlNodeSyntax node, DocumentationCommentTriviaSyntax comment, SourceText text)
    {
        if (node is XmlElementSyntax { EndTag.IsMissing: true })
            return false;

        TextSpan LineSpan = GetLineSpan(node, text);
        string Prefix = text.ToString(TextSpan.FromBounds(LineSpan.Start, node.SpanStart)).Trim();
        string Suffix = text.ToString(TextSpan.FromBounds(node.Span.End, LineSpan.End)).Trim();

        bool IsOwnPrefix = comment.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
            ? Prefix == SingleLinePrefix
            : Prefix.Length == 0 || Prefix == MultiLinePrefix;

        return IsOwnPrefix && Suffix.Length == 0;
    }

    private static async Task<Document> ReorderTagsAsync(Document document, List<DocumentationTag> tagList, ContractTagOrder order, CancellationToken cancellationToken)
    {
        SourceText Text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
        List<DocumentationTag> OrderedList = [.. tagList.OrderBy(order.GetPosition)];
        IEnumerable<TextChange> ChangeList = tagList.Zip(OrderedList, (place, tag) => new TextChange(GetLineSpan(place.Node, Text), Text.ToString(GetLineSpan(tag.Node, Text))));

        return document.WithText(Text.WithChanges(ChangeList));
    }

    // The lines that a tag occupies, without the last line break.
    private static TextSpan GetLineSpan(XmlNodeSyntax node, SourceText text)
        => TextSpan.FromBounds(text.Lines.GetLineFromPosition(node.SpanStart).Start, text.Lines.GetLineFromPosition(node.Span.End).End);
}
