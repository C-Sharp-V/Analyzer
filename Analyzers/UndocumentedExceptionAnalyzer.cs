namespace CSharpV.Analyzers;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

/// <summary>
/// Reports exceptions that a method may throw but does not document (CSV1001).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UndocumentedExceptionAnalyzer : DiagnosticAnalyzer
{
    private const string ExceptionName = "System.Exception";
    private const string OutOfMemoryExceptionName = "System.OutOfMemoryException";
    private const string StackOverflowExceptionName = "System.StackOverflowException";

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

            List<INamedTypeSymbol> IgnoredTypeList = GetIgnoredTypes(start.Compilation);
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

    private static List<INamedTypeSymbol> GetIgnoredTypes(Compilation compilation)
    {
        List<INamedTypeSymbol> IgnoredTypeList = [];

        foreach (string Name in new[] { OutOfMemoryExceptionName, StackOverflowExceptionName })
            if (compilation.GetTypeByMetadataName(Name) is INamedTypeSymbol Type)
                IgnoredTypeList.Add(Type);

        return IgnoredTypeList;
    }

    private static void AnalyzeDeclaration(SyntaxNodeAnalysisContext context, INamedTypeSymbol exceptionType, List<INamedTypeSymbol> ignoredTypeList, INamedTypeSymbol? argumentException)
    {
        // The diagnostic only applies to code with at least one documentation tag.
        if (!DocumentationTag.GetTags(context.Node).Any() ||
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
        HashSet<ITypeSymbol> ReportedTypeSet = new(SymbolEqualityComparer.Default);

        foreach (IThrowOperation Throw in GetThrows(Models, Code))
        {
            if (ThrownType.Get(Throw, Models, exceptionType) is not ITypeSymbol Thrown ||
                SymbolEqualityComparer.Default.Equals(Thrown, exceptionType) ||
                SkippedTypeList.Any(type => TypeHelper.IsOrDerivesFrom(Thrown, type)) ||
                DocumentedTypeList.Any(type => TypeHelper.IsOrDerivesFrom(Thrown, type)) ||
                ReportedTypeSet.Contains(Thrown) ||
                !ExceptionEscape.CanEscape(Models, Throw.Syntax, Thrown, context.CancellationToken) ||
                !IsReachable(Models, Throw.Syntax) ||
                !ReportedTypeSet.Add(Thrown))
            {
                continue;
            }

            context.ReportDiagnostic(Diagnostic.Create(Descriptors.UndocumentedException, Throw.Syntax.GetLocation(), Code.Kind, Code.Name, Thrown.Name));
        }
    }

    private static IEnumerable<IThrowOperation> GetThrows(SemanticModelProvider models, DocumentedCode code)
        => code.Roots.Select(root => models.GetModel(root.SyntaxTree).GetOperation(root))
                     .OfType<IOperation>()
                     .SelectMany(OperationWalker.GetOperations)
                     .OfType<IThrowOperation>();

    // A throw that cannot be reached throws nothing. A throw expression outside a statement, such as in an initializer, runs whenever the code runs.
    private static bool IsReachable(SemanticModelProvider models, SyntaxNode node)
        => node.FirstAncestorOrSelf<StatementSyntax>() is not StatementSyntax Statement ||
           models.GetModel(Statement.SyntaxTree).AnalyzeControlFlow(Statement) is not ControlFlowAnalysis Analysis ||
           Analysis.StartPointIsReachable;
}
