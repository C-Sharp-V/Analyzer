namespace CSharpV.Analyzers;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <content>
/// Reports invalid <c>accessor</c> attributes (CSV2011).
/// </content>
public sealed partial class ContractTagAnalyzer
{
    private static ImmutableArray<CodeMember> GetCoveredMembers(SemanticModelAnalysisContext context, MemberDeclarationSyntax member, DocumentedMember documented, DocumentationTag tag)
    {
        ImmutableArray<CodeMember> CoveredList = documented.GetCoveredMembers(tag, out AccessorProblem Problem);

        if (Problem != AccessorProblem.None && tag.FindAttribute(DocumentedMember.AccessorAttributeName) is XmlTextAttributeSyntax Attribute)
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.InvalidAccessor, Attribute.GetLocation(), GetAccessorMessage(context.SemanticModel, member, documented, Attribute, Problem)));

        return CoveredList;
    }

    // An <exception> tag is not reported by CSV2000, so its accessor attribute is checked on any member.
    private static void AnalyzeAccessorOnUnsupportedMember(SemanticModelAnalysisContext context, MemberDeclarationSyntax member, DocumentationTag tag)
    {
        if (tag.FindAttribute(DocumentedMember.AccessorAttributeName) is not XmlTextAttributeSyntax Attribute)
            return;

        GetKindAndName(context.SemanticModel, member, out LocalizableString Kind, out string Name);
        context.ReportDiagnostic(Diagnostic.Create(Descriptors.InvalidAccessor, Attribute.GetLocation(), new LocalizedFormat(nameof(Resources.AccessorNotOnProperty), Kind, Name)));
    }

    private static LocalizableString GetAccessorMessage(SemanticModel model, MemberDeclarationSyntax member, DocumentedMember documented, XmlTextAttributeSyntax attribute, AccessorProblem problem)
    {
        if (problem == AccessorProblem.NotPropertyOrIndexer)
        {
            GetKindAndName(model, member, out LocalizableString Kind, out string Name);
            return new LocalizedFormat(nameof(Resources.AccessorNotOnProperty), Kind, Name);
        }

        return problem == AccessorProblem.InvalidValue
            ? LocalizedText.Create(nameof(Resources.AccessorInvalidValue), ContractTag.GetValue(attribute))
            : new LocalizedFormat(problem == AccessorProblem.MissingGetter ? nameof(Resources.AccessorMissingGetter) : nameof(Resources.AccessorMissingSetter), documented.Kind, documented.Name);
    }
}
