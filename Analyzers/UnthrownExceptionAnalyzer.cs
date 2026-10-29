namespace CSharpV.Analyzers;

using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Reports exceptions that a method documents but cannot throw (CSV1002).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnthrownExceptionAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [Descriptors.UnthrownException];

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
            KnownTypes Types = new(start.Compilation);

            start.RegisterSyntaxNodeAction(
                node => AnalyzeDeclaration(node, Types),
                SyntaxKind.MethodDeclaration,
                SyntaxKind.ConstructorDeclaration,
                SyntaxKind.ClassDeclaration,
                SyntaxKind.StructDeclaration,
                SyntaxKind.RecordDeclaration,
                SyntaxKind.RecordStructDeclaration,
                SyntaxKind.InterfaceDeclaration,
                SyntaxKind.EnumDeclaration,
                SyntaxKind.DelegateDeclaration);
        });
    }

    private static void AnalyzeDeclaration(SyntaxNodeAnalysisContext context, KnownTypes types)
    {
        DocumentedCode? Code = null;
        SemanticModelProvider? Models = null;

        foreach (ExceptionTag Tag in ExceptionTag.GetTags(context.Node, context.SemanticModel, context.CancellationToken))
        {
            // Exception documents no exception, and NullReferenceException can be thrown by almost anything.
            if (SymbolEqualityComparer.Default.Equals(Tag.Type, types.Exception) || SymbolEqualityComparer.Default.Equals(Tag.Type, types.NullReference))
                continue;

            Code ??= DocumentedCode.Create(context.Node, context.SemanticModel, context.CancellationToken);
            Models ??= new SemanticModelProvider(context.SemanticModel);

            if (Code is null)
                return;

            ThrowSearch Search = new(Models, types, Tag.Type, context.CancellationToken);

            if (!Search.CanThrow(Code))
                context.ReportDiagnostic(Diagnostic.Create(Descriptors.UnthrownException, Tag.Attribute.GetLocation(), Code.Kind, Code.Name, Tag.Type.Name));
        }
    }
}
