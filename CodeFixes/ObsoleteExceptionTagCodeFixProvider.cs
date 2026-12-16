namespace CSharpV.CodeFixes;

using System.Collections.Immutable;
using System.Composition;
using System.Linq;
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
    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [Descriptors.ObsoleteExceptionTag.Id];

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        Document Document = context.Document;

        // ! A C# document always has a syntax tree.
        SyntaxNode Root = (await Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false))!;

        foreach (Diagnostic Diagnostic in context.Diagnostics)
        {
            XmlCrefAttributeSyntax Attribute = (XmlCrefAttributeSyntax)Root.FindNode(Diagnostic.Location.SourceSpan, findInsideTrivia: true);
            TextChange[] ChangeList = GetChanges(Attribute);

            if (ChangeList.Length == 0)
                continue;

            CodeAction Action = CodeAction.Create(
                Resources.ObsoleteExceptionTagTitle,
                cancellationToken => ConvertToPreconditionAsync(Document, ChangeList, cancellationToken),
                equivalenceKey: nameof(ObsoleteExceptionTagCodeFixProvider));

            context.RegisterCodeFix(Action, Diagnostic);
        }
    }

    private static async Task<Document> ConvertToPreconditionAsync(Document document, TextChange[] changeList, CancellationToken cancellationToken)
    {
        SourceText Text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);

        return document.WithText(Text.WithChanges(changeList));
    }

    // An element without its end tag extends to the end of the comment, so it cannot be converted.
    private static TextChange[] GetChanges(XmlCrefAttributeSyntax attribute)
    {
        SyntaxNode? AttributeParent = attribute.Parent;
        TextChange[] Result = [];

        if (AttributeParent is XmlEmptyElementSyntax EmptyElement)
        {
            Result = [
                     new TextChange(EmptyElement.Name.Span, ContractTag.PreconditionName),
                     .. GetConditionChanges(attribute, EmptyElement.Attributes),
                     ];
        }

        if (AttributeParent is XmlElementStartTagSyntax StartTag)
        {
            // ! The parent of a start tag is always the element that it starts.
            XmlElementSyntax Element = (XmlElementSyntax)StartTag.Parent!;

            if (!Element.EndTag.IsMissing)
            {
                Result = [
                         new TextChange(Element.StartTag.Name.Span, ContractTag.PreconditionName),
                         .. GetConditionChanges(attribute, Element.StartTag.Attributes),
                         new TextChange(Element.EndTag.Name.Span, ContractTag.PreconditionName),
                         ];
            }
        }

        return Result;
    }

    // The condition cannot be deduced from the exception tag, so it is left empty for the developer to write, unless the tag already has one.
    private static TextChange[] GetConditionChanges(XmlCrefAttributeSyntax attribute, SyntaxList<XmlAttributeSyntax> attributeList)
        => attributeList.Any(item => item.Name.Prefix is null && item.Name.LocalName.ValueText == ContractTag.ConditionAttributeName)
            ? []
            : [new TextChange(new TextSpan(attribute.SpanStart, 0), $"{ContractTag.ConditionAttributeName}=\"\" ")];
}
