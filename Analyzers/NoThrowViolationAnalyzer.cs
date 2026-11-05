namespace CSharpV.Analyzers;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Reports exceptions that a method, a constructor or an accessor declared not to throw may throw (CSV1005).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NoThrowViolationAnalyzer : DiagnosticAnalyzer
{
    private const string ExceptionName = "System.Exception";

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [Descriptors.NoThrowViolation];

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
            if (start.Compilation.GetTypeByMetadataName(ExceptionName) is not INamedTypeSymbol ExceptionType)
                return;

            // The exceptions of preconditions, ArgumentException and its derived types, are not reported.
            List<INamedTypeSymbol> IgnoredTypeList = EscapingThrow.GetOutOfScopeTypes(start.Compilation);

            if (ArgumentExceptionHelper.TryGetType(start.Compilation, out INamedTypeSymbol? ArgumentException))
                IgnoredTypeList.Add(ArgumentException);

            start.RegisterSyntaxNodeAction(
                node => AnalyzeDeclaration(node, ExceptionType, IgnoredTypeList),
                SyntaxKind.MethodDeclaration,
                SyntaxKind.ConstructorDeclaration,
                SyntaxKind.ClassDeclaration,
                SyntaxKind.StructDeclaration,
                SyntaxKind.RecordDeclaration,
                SyntaxKind.RecordStructDeclaration,
                SyntaxKind.PropertyDeclaration,
                SyntaxKind.IndexerDeclaration);
        });
    }

    private static void AnalyzeDeclaration(SyntaxNodeAnalysisContext context, INamedTypeSymbol exceptionType, List<INamedTypeSymbol> ignoredTypeList)
    {
        List<DocumentationTag> TagList = [.. DocumentationTag.GetTags(context.Node)];

        if (!TagList.Any(tag => tag.LocalName == ContractTag.NoThrowName) ||
            DocumentedMember.Create(context.Node, context.SemanticModel, context.CancellationToken) is not DocumentedMember Documented)
        {
            return;
        }

        // A tag whose accessor attribute selects no accessor covers no code member.
        List<ImmutableArray<CodeMember>> NoThrowCoverageList = GetCoverage(Documented, TagList, ContractTag.NoThrowName);
        List<ImmutableArray<CodeMember>> ExceptionCoverageList = GetCoverage(Documented, TagList, ExceptionTag.TagName);
        SemanticModelProvider Models = new(context.SemanticModel);

        foreach (CodeMember Member in Documented.Members)
        {
            if (!NoThrowCoverageList.Any(coverage => coverage.Contains(Member)) ||
                ExceptionCoverageList.Any(coverage => coverage.Contains(Member)) ||
                GetCode(context, Member) is not DocumentedCode Code)
            {
                continue;
            }

            foreach (EscapingThrow Throw in EscapingThrow.GetFirstOfEachType(Models, Code, exceptionType, type => IsIgnored(type, ignoredTypeList), context.CancellationToken))
                context.ReportDiagnostic(Diagnostic.Create(Descriptors.NoThrowViolation, Throw.Operation.Syntax.GetLocation(), Code.Kind, Code.Name, Throw.Type.Name));
        }
    }

    private static List<ImmutableArray<CodeMember>> GetCoverage(DocumentedMember documented, List<DocumentationTag> tagList, string localName)
        => [.. tagList.Where(tag => tag.LocalName == localName).Select(tag => documented.GetCoveredMembers(tag, out _))];

    private static DocumentedCode? GetCode(SyntaxNodeAnalysisContext context, CodeMember member)
        => member.IsAccessor
            ? DocumentedCode.CreateForAccessor(member, context.CancellationToken)
            : DocumentedCode.Create(member.Declaration, context.SemanticModel, context.CancellationToken);

    private static bool IsIgnored(ITypeSymbol type, List<INamedTypeSymbol> ignoredTypeList)
        => ignoredTypeList.Any(ignored => TypeHelper.IsOrDerivesFrom(type, ignored));
}
