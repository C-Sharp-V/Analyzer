namespace CSharpV.Analyzers;

using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Reports projects built with the C#V compiler that do not parse documentation comments (CSV1004).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DocumentationModeAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [Descriptors.DocumentationFileRequired];

    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is <see langword="null"/>.</exception>
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
            throw new ArgumentNullException(nameof(context));

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationAction(AnalyzeCompilation);
    }

    private static void AnalyzeCompilation(CompilationAnalysisContext context)
    {
        if (CSharpVCompiler.IsRunning(context.Options) && !IsDocumentationParsed(context.Compilation))
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.DocumentationFileRequired, Location.None));
    }

    // All the syntax trees of a compilation share the parse options of the project, which reflect the /doc option of the compiler.
    private static bool IsDocumentationParsed(Compilation compilation)
        => compilation.SyntaxTrees.FirstOrDefault() is not SyntaxTree Tree ||
           Tree.Options.DocumentationMode == DocumentationMode.Diagnose;
}
