namespace CSharpV.Analyzers;

using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Reports malformed, duplicate and misplaced <c>&lt;nothrow&gt;</c> tags (CSV2008 to CSV2010).
/// </summary>
public sealed partial class ContractTagAnalyzer
{
    private static void AnalyzeNoThrowTag(SemanticModelAnalysisContext context, ContractTag tag)
    {
        if (tag.Attributes.Count > 0)
        {
            XmlAttributeSyntax Attribute = tag.Attributes[0];
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.MalformedNoThrow, Attribute.GetLocation(), LocalizedText.Create(nameof(Resources.MalformedUnknownAttribute), Attribute.Name.ToString())));
        }
        else if (HasContent(tag.Content))
        {
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.MalformedNoThrow, tag.Name.GetLocation(), LocalizedText.Create(nameof(Resources.MalformedNotEmpty))));
        }
    }

    // Comments and processing instructions are neither child elements nor text, and are not content.
    private static bool HasContent(SyntaxList<XmlNodeSyntax> content)
        => content.Any(node => node switch
        {
            XmlTextSyntax Text => !IsWhitespace(Text.TextTokens),
            XmlCDataSectionSyntax CData => !IsWhitespace(CData.TextTokens),
            XmlCommentSyntax or XmlProcessingInstructionSyntax => false,
            _ => true,
        });

    // The /// prefixes are trivia of the tokens, and are not part of their text.
    private static bool IsWhitespace(SyntaxTokenList tokenList)
        => tokenList.All(token => string.IsNullOrWhiteSpace(token.ValueText));

    private static void AnalyzeNoThrowTags(SemanticModelAnalysisContext context, MethodDeclarationSyntax method, List<ContractTag> tagList)
    {
        List<ContractTag> NoThrowList = [.. tagList.Where(tag => tag.Kind == ContractTagKind.NoThrow)];

        if (NoThrowList.Count == 0)
            return;

        string MethodName = method.Identifier.ValueText;

        if (DocumentationTag.HasTag(method, ExceptionTag.TagName))
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.NoThrowWithExceptionTags, NoThrowList[0].Name.GetLocation(), MethodName));

        foreach (ContractTag Duplicate in NoThrowList.Skip(1))
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.DuplicateNoThrow, Duplicate.Name.GetLocation(), MethodName));
    }
}
