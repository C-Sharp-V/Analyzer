namespace CSharpV.Analyzers;

using System;
using System.Collections.Immutable;
using CSharpV.Cawd.Analyzer;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Reports the errors found by the verification of the code contracts in the background (CSV3000).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CodeContractAnalyzer : DiagnosticAnalyzer
{
    #region Init
    /// <summary>
    /// Initializes a new instance of the <see cref="CodeContractAnalyzer"/> class.
    /// </summary>
    public CodeContractAnalyzer()
        : this(OpenVerification)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CodeContractAnalyzer"/> class.
    /// </summary>
    /// <param name="openVerification">The function that opens the verification of a compilation, and returns the function that gets the errors of a syntax tree.</param>
    internal CodeContractAnalyzer(Func<Compilation, AnalyzerOptions, Func<SyntaxTree, ImmutableArray<VerificationError>>> openVerification)
    {
        OpenVerificationHandler = openVerification;
    }
    #endregion

    #region Properties
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [Descriptors.CodeContractError];
    #endregion

    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is <see langword="null"/>.</exception>
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
            throw new ArgumentNullException(nameof(context));

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(start =>
        {
            Func<SyntaxTree, ImmutableArray<VerificationError>> GetErrors = OpenVerificationHandler(start.Compilation, start.Options);

            start.RegisterSemanticModelAction(model => ReportErrors(model, GetErrors(model.SemanticModel.SyntaxTree)));
        });
    }

    private static Func<SyntaxTree, ImmutableArray<VerificationError>> OpenVerification(Compilation compilation, AnalyzerOptions options)
        => CawdAnalyzer.OpenCawdAnalyzer(compilation, options).GetVerificationResults;

    private static void ReportErrors(SemanticModelAnalysisContext context, ImmutableArray<VerificationError> errors)
    {
        foreach (VerificationError Error in errors)
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.CodeContractError, Error.Location, Error.AdditionalLocations, Error.Id, Error.Message));
    }

    private readonly Func<Compilation, AnalyzerOptions, Func<SyntaxTree, ImmutableArray<VerificationError>>> OpenVerificationHandler;
}
