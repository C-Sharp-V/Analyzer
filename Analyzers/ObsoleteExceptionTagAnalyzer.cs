namespace CSharpV.Analyzers;

using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Reports <c>&lt;exception&gt;</c> tags of methods that should be preconditions (CSV1000).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ObsoleteExceptionTagAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    /// The name of the <c>&lt;exception&gt;</c> tag.
    /// </summary>
    public const string ExceptionTagName = "exception";

    /// <summary>
    /// The name of the <c>cref</c> attribute.
    /// </summary>
    public const string CrefAttributeName = "cref";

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
        foreach (DocumentationTag Tag in DocumentationTag.GetTags(context.Node))
        {
            if (Tag.LocalName != ExceptionTagName ||
                Tag.FindAttribute(CrefAttributeName) is not XmlCrefAttributeSyntax Attribute ||
                context.SemanticModel.GetSymbolInfo(Attribute.Cref, context.CancellationToken).Symbol is not INamedTypeSymbol Type ||
                !ArgumentExceptionHelper.IsOrDerivesFrom(Type, argumentException))
            {
                continue;
            }

            context.ReportDiagnostic(Diagnostic.Create(Descriptors.ObsoleteExceptionTag, Attribute.GetLocation(), Type.Name));
        }
    }
}
