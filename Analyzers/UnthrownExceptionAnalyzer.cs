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
/// Reports exceptions that a method, a constructor, a property or an indexer documents but cannot throw (CSV1002).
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
                node => DeclarationContext.Analyze(node, declaration => AnalyzeDeclaration(declaration, Types)),
                SyntaxKind.MethodDeclaration,
                SyntaxKind.ConstructorDeclaration,
                SyntaxKind.ClassDeclaration,
                SyntaxKind.StructDeclaration,
                SyntaxKind.RecordDeclaration,
                SyntaxKind.RecordStructDeclaration,
                SyntaxKind.InterfaceDeclaration,
                SyntaxKind.EnumDeclaration,
                SyntaxKind.DelegateDeclaration,
                SyntaxKind.PropertyDeclaration,
                SyntaxKind.IndexerDeclaration);
        });
    }

    private static void AnalyzeDeclaration(DeclarationContext context, KnownTypes types)
    {
        List<ExceptionTag> TagList = [.. ExceptionTag.GetTags(context.Node, context.SemanticModel, context.CancellationToken).Where(tag => IsChecked(tag, types))];

        // Stryker disable once Statement : without exception tags to check, the loops below report nothing, so the return only saves that work.
        if (TagList.Count == 0)
            return;

        SemanticModelProvider Models = new(context.SemanticModel);

        if (context.Node is BasePropertyDeclarationSyntax)
            AnalyzeProperty(context, types, Models, TagList);
        else
            AnalyzeMethod(context, types, Models, TagList);
    }

    // Exception documents no exception, and NullReferenceException can be thrown by almost anything.
    private static bool IsChecked(ExceptionTag tag, KnownTypes types)
        => !SymbolEqualityComparer.Default.Equals(tag.Type, types.Exception) && !SymbolEqualityComparer.Default.Equals(tag.Type, types.NullReference);

    private static void AnalyzeMethod(DeclarationContext context, KnownTypes types, SemanticModelProvider models, List<ExceptionTag> tagList)
    {
        if (DocumentedCode.Create(context.Node, context.SemanticModel, context.CancellationToken) is not DocumentedCode Code)
            return;

        foreach (ExceptionTag Tag in tagList)
            if (!CanThrow(context, types, models, Code, Tag))
                Report(context, Code.Kind, Code.Name, Tag);
    }

    private static void AnalyzeProperty(DeclarationContext context, KnownTypes types, SemanticModelProvider models, List<ExceptionTag> tagList)
    {
        if (DocumentedMember.Create(context.Node, context.SemanticModel, context.CancellationToken) is not DocumentedMember Documented)
            return;

        foreach (ExceptionTag Tag in tagList)
        {
            ImmutableArray<CodeMember> CoveredMembers = Documented.GetCoveredMembers(Tag.Tag, out _);

            // A tag without an accessor attribute doesn't say which accessor throws, so it is valid if any of them can.
            if (CoveredMembers.IsEmpty || CoveredMembers.Any(member => CanAccessorThrow(context, types, models, member, Tag)))
                continue;

            if (CoveredMembers.Length == 1)
                Report(context, CoveredMembers[0].CapitalizedKind, CoveredMembers[0].Name, Tag);
            else
                Report(context, Documented.Kind, Documented.Name, Tag);
        }
    }

    // The exceptions of an accessor without a body are thrown by implementations the analyzer does not see.
    private static bool CanAccessorThrow(DeclarationContext context, KnownTypes types, SemanticModelProvider models, CodeMember accessor, ExceptionTag tag)
        => accessor.Symbol.IsAbstract ||
           accessor.Symbol.IsExtern ||
           CanThrow(context, types, models, DocumentedCode.CreateForAccessor(accessor, context.CancellationToken), tag);

    private static bool CanThrow(DeclarationContext context, KnownTypes types, SemanticModelProvider models, DocumentedCode code, ExceptionTag tag)
        => new ThrowSearch(models, types, tag.Type, context.CancellationToken).CanThrow(code);

    private static void Report(DeclarationContext context, LocalizableString kind, string name, ExceptionTag tag)
        => context.ReportDiagnostic(Diagnostic.Create(Descriptors.UnthrownException, tag.Attribute.GetLocation(), kind, name, tag.Type.Name));
}
