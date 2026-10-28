namespace CSharpV.Analyzers;

using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Reports problems in <c>&lt;precondition&gt;</c> and <c>&lt;postcondition&gt;</c> tags (CSV2000 to CSV2007).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ContractTagAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [
        Descriptors.ContractTagNotSupported,
        Descriptors.MalformedPrecondition,
        Descriptors.UnresolvedExceptionType,
        Descriptors.InvalidExceptionType,
        Descriptors.InvalidPreconditionCondition,
        Descriptors.MalformedPostcondition,
        Descriptors.InvalidPostconditionCondition,
        Descriptors.DescriptionWithoutPeriod,
    ];

    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is <see langword="null"/>.</exception>
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
            throw new ArgumentNullException(nameof(context));

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
    }
}
