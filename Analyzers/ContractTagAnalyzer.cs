namespace CSharpV.Analyzers;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Reports problems in <c>&lt;precondition&gt;</c>, <c>&lt;postcondition&gt;</c> and <c>&lt;nothrow&gt;</c> tags (CSV2000 to CSV2010).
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

        foreach (MemberDeclarationSyntax Member in GetDocumentableMembers(Root))
            AnalyzeMember(context, Member, isCSharpV, ConditionList);

        ValidateConditions(context, ConditionList);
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

        if (member is not MethodDeclarationSyntax Method)
        {
            foreach (ContractTag Tag in TagList)
                ReportNotSupported(context, member, Tag);

            return;
        }

        foreach (ContractTag Tag in TagList)
            AnalyzeMethodTag(context, Method, Tag, isCSharpV, conditionList);

        AnalyzeNoThrowTags(context, Method, TagList);
    }

    private static void AnalyzeMethodTag(SemanticModelAnalysisContext context, MethodDeclarationSyntax method, ContractTag tag, bool isCSharpV, List<ContractCondition> conditionList)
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
            AnalyzeExceptionType(context, method, tag);

        if (isCSharpV)
            AddCondition(context, method, tag, conditionList);
    }

    private static IEnumerable<ContractTag> GetContractTags(MemberDeclarationSyntax member)
        => DocumentationTag.GetTags(member)
                           .Where(tag => tag.LocalName is ContractTag.PreconditionName or ContractTag.PostconditionName or ContractTag.NoThrowName)
                           .Select(tag => new ContractTag(tag));
}
