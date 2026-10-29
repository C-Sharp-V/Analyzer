namespace CSharpV.CodeFixes;

using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;
using CSharpV.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

/// <summary>
/// Converts an obsolete <c>&lt;exception&gt;</c> tag to a <c>&lt;precondition&gt;</c> tag with an empty condition (CSV1000).
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ObsoleteExceptionTagCodeFixProvider))]
[Shared]
public sealed class ObsoleteExceptionTagCodeFixProvider : CodeFixProvider
{
    private const string Title = "Convert to precondition";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [Descriptors.ObsoleteExceptionTag.Id];

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        Document Document = context.Document;

        if (await Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false) is not SyntaxNode Root)
            return;

        foreach (Diagnostic Diagnostic in context.Diagnostics)
        {
            if (Root.FindNode(Diagnostic.Location.SourceSpan, findInsideTrivia: true) is not XmlCrefAttributeSyntax Attribute)
                continue;

            CodeAction Action = CodeAction.Create(
                Title,
                cancellationToken => ConvertToPreconditionAsync(Document, Attribute, cancellationToken),
                equivalenceKey: nameof(ObsoleteExceptionTagCodeFixProvider));

            context.RegisterCodeFix(Action, Diagnostic);
        }
    }

    private static async Task<Document> ConvertToPreconditionAsync(Document document, XmlCrefAttributeSyntax attribute, CancellationToken cancellationToken)
    {
        SourceText Text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
        TextChange[] ChangeList = GetChanges(attribute);

        return ChangeList.Length > 0 ? document.WithText(Text.WithChanges(ChangeList)) : document;
    }

    private static TextChange[] GetChanges(XmlCrefAttributeSyntax attribute)
    {
        // The condition cannot be deduced from the exception tag, so it is left empty for the developer to write.
        string NewAttributes = $"{ContractTag.ConditionAttributeName}=\"\" {ContractTag.ExceptionAttributeName}=\"{attribute.Cref}\"";
        TextChange AttributeChange = new(attribute.Span, NewAttributes);

        return attribute.Parent switch
        {
            XmlElementStartTagSyntax { Parent: XmlElementSyntax Element } =>
            [
                new TextChange(Element.StartTag.Name.Span, ContractTag.PreconditionName),
                AttributeChange,
                new TextChange(Element.EndTag.Name.Span, ContractTag.PreconditionName),
            ],
            XmlEmptyElementSyntax EmptyElement =>
            [
                new TextChange(EmptyElement.Name.Span, ContractTag.PreconditionName),
                AttributeChange,
            ],
            _ => [],
        };
    }
}
