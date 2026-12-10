namespace CSharpV.Analyzers;

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <content>
/// Reports malformed, duplicate and misplaced <c>&lt;nothrow&gt;</c> tags (CSV2008 to CSV2010).
/// </content>
public sealed partial class ContractTagAnalyzer
{
    private static void AnalyzeNoThrowTag(SemanticModelAnalysisContext context, ContractTag tag)
    {
        // The accessor attribute is allowed whatever the member and the value: CSV2011 checks them.
        if (tag.Attributes.FirstOrDefault(attribute => !IsAccessorAttribute(attribute)) is XmlAttributeSyntax Attribute)
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.MalformedNoThrow, Attribute.GetLocation(), LocalizedText.Create(nameof(Resources.MalformedUnknownAttribute), Attribute.Name.ToString())));
        else if (HasContent(tag.Content))
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.MalformedNoThrow, tag.Name.GetLocation(), LocalizedText.Create(nameof(Resources.MalformedNotEmpty))));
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

    // The tags are considered per code member, and a tag is reported once, naming the first code member, the get accessor before the set or init accessor.
    private static void AnalyzeNoThrowTags(SemanticModelAnalysisContext context, DocumentedMember documented, List<CoveredTag> noThrowList, List<ImmutableArray<CodeMember>> exceptionCoverageList)
    {
        Dictionary<ContractTag, CodeMember> ConflictTable = [];
        Dictionary<ContractTag, CodeMember> DuplicateTable = [];

        foreach (CodeMember Member in documented.Members)
        {
            List<ContractTag> CoveringList = [.. noThrowList.Where(item => item.Members.Contains(Member)).Select(item => item.Tag)];

            if (CoveringList.Count == 0)
                continue;

            if (exceptionCoverageList.Any(coverage => coverage.Contains(Member)))
                AddFirst(ConflictTable, CoveringList[0], Member);

            foreach (ContractTag Duplicate in CoveringList.Skip(1))
                AddFirst(DuplicateTable, Duplicate, Member);
        }

        foreach (CoveredTag Item in noThrowList)
        {
            if (ConflictTable.TryGetValue(Item.Tag, out CodeMember? Conflict))
                context.ReportDiagnostic(Diagnostic.Create(Descriptors.NoThrowWithExceptionTags, Item.Tag.Name.GetLocation(), Conflict.LowercaseKind, Conflict.Name));

            if (DuplicateTable.TryGetValue(Item.Tag, out CodeMember? Duplicate))
                context.ReportDiagnostic(Diagnostic.Create(Descriptors.DuplicateNoThrow, Item.Tag.Name.GetLocation(), Duplicate.CapitalizedKind, Duplicate.Name));
        }
    }

    private static void AddFirst(Dictionary<ContractTag, CodeMember> table, ContractTag tag, CodeMember member)
    {
        if (!table.ContainsKey(tag))
            table.Add(tag, member);
    }
}
