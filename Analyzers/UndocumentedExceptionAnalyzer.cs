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
/// Reports exceptions that a method may throw but does not document (CSV1001).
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

            List<INamedTypeSymbol> IgnoredTypeList = EscapingThrow.GetOutOfScopeTypes(start.Compilation);
            _ = ArgumentExceptionHelper.TryGetType(start.Compilation, out INamedTypeSymbol? ArgumentException);

            start.RegisterSyntaxNodeAction(
                node => AnalyzeDeclaration(node, ExceptionType, IgnoredTypeList, ArgumentException),
                SyntaxKind.MethodDeclaration,
                SyntaxKind.ConstructorDeclaration,
                SyntaxKind.ClassDeclaration,
                SyntaxKind.StructDeclaration,
                SyntaxKind.RecordDeclaration,
                SyntaxKind.RecordStructDeclaration);
        });
    }

    private static void AnalyzeDeclaration(SyntaxNodeAnalysisContext context, INamedTypeSymbol exceptionType, List<INamedTypeSymbol> ignoredTypeList, INamedTypeSymbol? argumentException)
    {
        // The diagnostic only applies to code with at least one documentation tag, and the throws of code declared not to throw are reported by CSV1005.
        if (!DocumentationTag.GetTags(context.Node).Any() ||
            ContractTag.IsDeclaredNoThrow(context.Node) ||
            DocumentedCode.Create(context.Node, context.SemanticModel, context.CancellationToken) is not DocumentedCode { IsConstructor: var IsConstructor } Code ||
            (context.Node is BaseTypeDeclarationSyntax && !IsConstructor))
        {
            return;
        }

        List<INamedTypeSymbol> DocumentedTypeList = [.. ExceptionTag.GetTags(context.Node, context.SemanticModel, context.CancellationToken)
                                                         .Select(tag => tag.Type)
                                                         .Where(type => !SymbolEqualityComparer.Default.Equals(type, exceptionType))];

        // The ignored types are not checked, and ArgumentException is ignored in methods, which will use preconditions instead.
        List<INamedTypeSymbol> SkippedTypeList = [.. ignoredTypeList];

        if (!IsConstructor && argumentException is not null)
            SkippedTypeList.Add(argumentException);

        SemanticModelProvider Models = new(context.SemanticModel);

        foreach (EscapingThrow Throw in EscapingThrow.GetFirstOfEachType(Models, Code, exceptionType, type => IsIgnored(type, exceptionType, SkippedTypeList, DocumentedTypeList), context.CancellationToken))
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.UndocumentedException, Throw.Operation.Syntax.GetLocation(), Code.Kind, Code.Name, Throw.Type.Name));
    }

    private static bool IsIgnored(ITypeSymbol type, INamedTypeSymbol exceptionType, List<INamedTypeSymbol> skippedTypeList, List<INamedTypeSymbol> documentedTypeList)
        => SymbolEqualityComparer.Default.Equals(type, exceptionType) ||
           skippedTypeList.Any(skipped => TypeHelper.IsOrDerivesFrom(type, skipped)) ||
           documentedTypeList.Any(documented => TypeHelper.IsOrDerivesFrom(type, documented));
}
