namespace CSharpV.Analyzers;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Reports problems in <c>&lt;precondition&gt;</c>, <c>&lt;postcondition&gt;</c>, <c>&lt;nothrow&gt;</c> and <c>&lt;invariant&gt;</c> tags, and in the <c>accessor</c> attribute of the contract tags and of <c>&lt;exception&gt;</c> tags (CSV2000 to CSV2016).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed partial class ContractTagAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [
        Descriptors.ContractTagNotSupported,
        Descriptors.MalformedPrecondition,
        Descriptors.ExceptionIsNotType,
        Descriptors.InvalidExceptionType,
        Descriptors.InvalidPreconditionCondition,
        Descriptors.MalformedPostcondition,
        Descriptors.InvalidPostconditionCondition,
        Descriptors.DescriptionWithoutPeriod,
        Descriptors.MalformedNoThrow,
        Descriptors.DuplicateNoThrow,
        Descriptors.NoThrowWithExceptionTags,
        Descriptors.InvalidAccessor,
        Descriptors.InvariantNotSupported,
        Descriptors.MalformedInvariant,
        Descriptors.InvalidInvariantCondition,
        Descriptors.InvariantReadsMutableState,
        Descriptors.SameOldValue,
    ];

    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is <see langword="null"/>.</exception>
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
            throw new ArgumentNullException(nameof(context));

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            bool IsCSharpV = CSharpVCompiler.IsRunning(start.Options);
            start.RegisterSemanticModelAction(model => AnalyzeSemanticModel(model, IsCSharpV));
        });
    }

    private static void AnalyzeSemanticModel(SemanticModelAnalysisContext context, bool isCSharpV)
    {
        SyntaxNode Root = context.SemanticModel.SyntaxTree.GetRoot(context.CancellationToken);
        List<ContractCondition> ConditionList = [];
        List<InvariantCondition> InvariantList = [];

        foreach (MemberDeclarationSyntax Member in GetDocumentableMembers(Root))
        {
            AnalyzeMember(context, Member, isCSharpV, ConditionList);
            AnalyzeInvariants(context, Member, isCSharpV, InvariantList);
        }

        ValidateConditions(context, ConditionList, InvariantList);
    }

    private static IEnumerable<MemberDeclarationSyntax> GetDocumentableMembers(SyntaxNode root)
    {
        foreach (SyntaxNode Node in root.DescendantNodes(node => node is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax or TypeDeclarationSyntax or EnumDeclarationSyntax))
            if (Node is MemberDeclarationSyntax Member and not (BaseNamespaceDeclarationSyntax or GlobalStatementSyntax or IncompleteMemberSyntax))
                yield return Member;
    }

    private static void AnalyzeMember(SemanticModelAnalysisContext context, MemberDeclarationSyntax member, bool isCSharpV, List<ContractCondition> conditionList)
    {
        List<ContractTag> TagList = [.. GetContractTags(member)];
        List<DocumentationTag> ExceptionTagList = [.. DocumentationTag.GetTags(member).Where(tag => tag.LocalName == ExceptionTag.TagName)];

        if (DocumentedMember.Create(member, context.SemanticModel, context.CancellationToken) is not DocumentedMember Documented)
        {
            foreach (ContractTag Tag in TagList)
                ReportNotSupported(context, member, Tag);

            foreach (DocumentationTag Tag in ExceptionTagList)
                AnalyzeAccessorOnUnsupportedMember(context, member, Tag);

            return;
        }

        List<CoveredTag> NoThrowList = [];

        foreach (ContractTag Tag in TagList)
        {
            ImmutableArray<CodeMember> CoveredList = GetCoveredMembers(context, member, Documented, Tag.Tag);

            if (Tag.Kind == ContractTagKind.NoThrow)
                NoThrowList.Add(new CoveredTag(Tag, CoveredList));

            AnalyzeTag(context, Tag, CoveredList, isCSharpV, conditionList);
        }

        List<ImmutableArray<CodeMember>> ExceptionCoverageList = [.. ExceptionTagList.Select(tag => GetCoveredMembers(context, member, Documented, tag))];

        AnalyzeNoThrowTags(context, Documented, NoThrowList, ExceptionCoverageList);
    }

    private static void AnalyzeTag(SemanticModelAnalysisContext context, ContractTag tag, ImmutableArray<CodeMember> coveredList, bool isCSharpV, List<ContractCondition> conditionList)
    {
        if (tag.Kind == ContractTagKind.NoThrow)
        {
            AnalyzeNoThrowTag(context, tag);
            return;
        }

        AnalyzeDescription(context, tag);

        if (IsMalformed(context, tag))
            return;

        if (tag.Kind == ContractTagKind.Precondition)
            AnalyzeExceptionType(context, tag, coveredList);

        if (isCSharpV)
            AddConditions(context, tag, coveredList, conditionList);
    }

    private static IEnumerable<ContractTag> GetContractTags(MemberDeclarationSyntax member)
        => DocumentationTag.GetTags(member)
                           .Where(tag => tag.LocalName is ContractTag.PreconditionName or ContractTag.PostconditionName or ContractTag.NoThrowName)
                           .Select(tag => new ContractTag(tag));
}
