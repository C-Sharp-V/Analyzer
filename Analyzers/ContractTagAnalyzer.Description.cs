namespace CSharpV.Analyzers;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <content>
/// Reports descriptions of contract tags that do not end with a period (CSV2007).
/// </content>
public sealed partial class ContractTagAnalyzer
{
    private static void AnalyzeDescription(SemanticModelAnalysisContext context, ContractTag tag)
    {
        if (IsEmptyOrEndsWithPeriod(tag.Content))
            return;

        context.ReportDiagnostic(Diagnostic.Create(Descriptors.DescriptionWithoutPeriod, tag.Name.GetLocation(), tag.DisplayName));
    }

    private static bool IsEmptyOrEndsWithPeriod(SyntaxList<XmlNodeSyntax> content)
    {
        for (int i = content.Count - 1; i >= 0; i--)
        {
            switch (content[i])
            {
                case XmlTextSyntax Text when TryGetLastCharacter(Text.TextTokens, out char Last):
                    return Last == '.';
                case XmlCDataSectionSyntax CData when TryGetLastCharacter(CData.TextTokens, out char Last):
                    return Last == '.';
                case XmlTextSyntax or XmlCDataSectionSyntax or XmlCommentSyntax or XmlProcessingInstructionSyntax:
                    break;
                default:
                    return false;
            }
        }

        return true;
    }

    private static bool TryGetLastCharacter(SyntaxTokenList tokenList, out char last)
    {
        for (int i = tokenList.Count - 1; i >= 0; i--)
        {
            string Text = tokenList[i].ValueText.TrimEnd();

            if (Text.Length > 0)
            {
                last = Text[^1];
                return true;
            }
        }

        last = default;
        return false;
    }
}
