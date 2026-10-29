namespace CSharpV.Analyzers;

using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Reports <c>&lt;exception&gt;</c> tags of methods that should be preconditions (CSV1000).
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
            if (CSharpVCompiler.IsRunning(start.Options) && ArgumentExceptionHelper.TryGetType(start.Compilation, out INamedTypeSymbol? ArgumentException))
                start.RegisterSyntaxNodeAction(node => AnalyzeMethod(node, ArgumentException), SyntaxKind.MethodDeclaration);
        });
    }

    private static void AnalyzeMethod(SyntaxNodeAnalysisContext context, INamedTypeSymbol argumentException)
    {
        foreach (ExceptionTag Tag in ExceptionTag.GetTags(context.Node, context.SemanticModel, context.CancellationToken))
            if (TypeHelper.IsOrDerivesFrom(Tag.Type, argumentException))
                context.ReportDiagnostic(Diagnostic.Create(Descriptors.ObsoleteExceptionTag, Tag.Attribute.GetLocation(), Tag.Type.Name));
    }
}
