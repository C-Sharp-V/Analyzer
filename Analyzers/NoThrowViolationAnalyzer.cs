namespace CSharpV.Analyzers;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Reports exceptions that a method declared not to throw may throw (CSV1005).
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

            start.RegisterSyntaxNodeAction(node => AnalyzeMethod(node, ExceptionType, IgnoredTypeList), SyntaxKind.MethodDeclaration);
        });
    }

    private static void AnalyzeMethod(SyntaxNodeAnalysisContext context, INamedTypeSymbol exceptionType, List<INamedTypeSymbol> ignoredTypeList)
    {
        if (!ContractTag.IsDeclaredNoThrow(context.Node) ||
            DocumentedCode.Create(context.Node, context.SemanticModel, context.CancellationToken) is not DocumentedCode Code)
        {
            return;
        }

        SemanticModelProvider Models = new(context.SemanticModel);

        foreach (EscapingThrow Throw in EscapingThrow.GetFirstOfEachType(Models, Code, exceptionType, type => IsIgnored(type, ignoredTypeList), context.CancellationToken))
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.NoThrowViolation, Throw.Operation.Syntax.GetLocation(), Code.Name, Throw.Type.Name));
    }

    private static bool IsIgnored(ITypeSymbol type, List<INamedTypeSymbol> ignoredTypeList)
        => ignoredTypeList.Any(ignored => TypeHelper.IsOrDerivesFrom(type, ignored));
}
