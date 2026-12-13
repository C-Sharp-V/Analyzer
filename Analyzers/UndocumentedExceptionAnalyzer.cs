namespace CSharpV.Analyzers;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Reports exceptions that a method, a constructor or an accessor may throw but does not document (CSV1001).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UndocumentedExceptionAnalyzer : DiagnosticAnalyzer
{
    private const string ExceptionName = "System.Exception";

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [Descriptors.UndocumentedException];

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

            // The out of scope types are not checked, and ArgumentException is ignored, since methods, constructors and accessors will use preconditions instead.
            List<INamedTypeSymbol> SkippedTypeList = EscapingThrow.GetOutOfScopeTypes(start.Compilation);

            if (ArgumentExceptionHelper.TryGetType(start.Compilation, out INamedTypeSymbol? ArgumentException))
                SkippedTypeList.Add(ArgumentException);

            start.RegisterSyntaxNodeAction(
                node => DeclarationContext.Analyze(node, declaration => AnalyzeDeclaration(declaration, ExceptionType, SkippedTypeList)),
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

    private static void AnalyzeDeclaration(DeclarationContext context, INamedTypeSymbol exceptionType, List<INamedTypeSymbol> skippedTypeList)
    {
        List<DocumentationTag> TagList = [.. DocumentationTag.GetTags(context.Node)];

        // The diagnostic only applies to code with at least one documentation tag.
        if (TagList.Count == 0)
            return;

        if (context.Node is BasePropertyDeclarationSyntax)
            AnalyzeProperty(context, TagList, exceptionType, skippedTypeList);
        else
            AnalyzeMethod(context, exceptionType, skippedTypeList);
    }

    private static void AnalyzeMethod(DeclarationContext context, INamedTypeSymbol exceptionType, List<INamedTypeSymbol> skippedTypeList)
    {
        // The throws of code declared not to throw are reported by CSV1005.
        if (ContractTag.IsDeclaredNoThrow(context.Node) ||
            DocumentedCode.Create(context.Node, context.SemanticModel, context.CancellationToken) is not DocumentedCode { IsConstructor: var IsConstructor } Code ||
            (context.Node is BaseTypeDeclarationSyntax && !IsConstructor))
        {
            return;
        }

        List<INamedTypeSymbol> DocumentedTypeList = [.. ExceptionTag.GetTags(context.Node, context.SemanticModel, context.CancellationToken).Select(tag => tag.Type)];

        Report(context, Code, exceptionType, skippedTypeList, DocumentedTypeList);
    }

    private static void AnalyzeProperty(DeclarationContext context, List<DocumentationTag> tagList, INamedTypeSymbol exceptionType, List<INamedTypeSymbol> skippedTypeList)
    {
        if (DocumentedMember.Create(context.Node, context.SemanticModel, context.CancellationToken) is not DocumentedMember Documented)
            return;

        List<ExceptionTag> ExceptionTagList = [.. ExceptionTag.GetTags(context.Node, context.SemanticModel, context.CancellationToken)];

        // Each accessor is checked against the tags that cover it, and the throws of an accessor declared not to throw are reported by CSV1005.
        foreach (CodeMember Member in Documented.Members)
        {
            if (Documented.IsDeclaredNoThrow(tagList, Member))
                continue;

            List<INamedTypeSymbol> DocumentedTypeList = [.. ExceptionTagList.Where(tag => Documented.GetCoveredMembers(tag.Tag, out _).Contains(Member)).Select(tag => tag.Type)];

            Report(context, DocumentedCode.CreateForAccessor(Member, context.CancellationToken), exceptionType, skippedTypeList, DocumentedTypeList);
        }
    }

    private static void Report(DeclarationContext context, DocumentedCode code, INamedTypeSymbol exceptionType, List<INamedTypeSymbol> skippedTypeList, List<INamedTypeSymbol> documentedTypeList)
    {
        // A tag for Exception documents no exception.
        List<INamedTypeSymbol> DocumentedTypeList = [.. documentedTypeList.Where(type => !SymbolEqualityComparer.Default.Equals(type, exceptionType))];
        SemanticModelProvider Models = new(context.SemanticModel);

        foreach (EscapingThrow Throw in EscapingThrow.GetFirstOfEachType(Models, code, exceptionType, type => IsIgnored(type, exceptionType, skippedTypeList, DocumentedTypeList), context.CancellationToken))
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.UndocumentedException, Throw.Operation.Syntax.GetLocation(), code.Kind, code.Name, Throw.Type.Name));
    }

    private static bool IsIgnored(ITypeSymbol type, INamedTypeSymbol exceptionType, List<INamedTypeSymbol> skippedTypeList, List<INamedTypeSymbol> documentedTypeList)
        => SymbolEqualityComparer.Default.Equals(type, exceptionType) ||
           skippedTypeList.Any(skipped => TypeHelper.IsOrDerivesFrom(type, skipped)) ||
           documentedTypeList.Any(documented => TypeHelper.IsOrDerivesFrom(type, documented));
}
