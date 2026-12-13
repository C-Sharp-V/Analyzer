namespace CSharpV.Analyzers;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Reports <c>&lt;exception&gt;</c> tags of methods, constructors, properties and indexers that should be preconditions (CSV1000).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ObsoleteExceptionTagAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [Descriptors.ObsoleteExceptionTag];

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
            if (!CSharpVCompiler.IsRunning(start.Options) || !ArgumentExceptionHelper.TryGetType(start.Compilation, out INamedTypeSymbol? ArgumentException))
                return;

            start.RegisterSyntaxNodeAction(
                node => DeclarationContext.Analyze(node, declaration => AnalyzeDeclaration(declaration, ArgumentException)),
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

    // The diagnostic is reported only on members that support <precondition>, which replaces the tag.
    private static void AnalyzeDeclaration(DeclarationContext context, INamedTypeSymbol argumentException)
    {
        List<ExceptionTag> ObsoleteList = [.. ExceptionTag.GetTags(context.Node, context.SemanticModel, context.CancellationToken).Where(tag => TypeHelper.IsOrDerivesFrom(tag.Type, argumentException))];

        if (ObsoleteList.Count == 0 ||
            UnionHelper.IsUnionMember(context.Node) ||
            DocumentedMember.Create(context.Node, context.SemanticModel, context.CancellationToken) is null)
        {
            return;
        }

        foreach (ExceptionTag Tag in ObsoleteList)
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.ObsoleteExceptionTag, Tag.Attribute.GetLocation(), Tag.Type.Name));
    }
}
