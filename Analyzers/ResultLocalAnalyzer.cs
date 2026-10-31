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
/// Reports methods that declare a local variable called <c>result</c> and return something else (CSV1003).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ResultLocalAnalyzer : DiagnosticAnalyzer
{
    private const string ResultName = "result";

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [Descriptors.ResultLocalNotReturned];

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
            if (CSharpVCompiler.IsRunning(start.Options))
                start.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration);
        });
    }

    private static void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        if (context.Node is not MethodDeclarationSyntax { Body: BlockSyntax Body } Method || !DeclaresResultLocal(Body))
            return;

        foreach (ReturnStatementSyntax Return in GetReturnStatements(Body))
            if (Return.Expression is ExpressionSyntax Expression && !IsResultName(Expression))
                context.ReportDiagnostic(Diagnostic.Create(Descriptors.ResultLocalNotReturned, Return.GetLocation(), Method.Identifier.ValueText));
    }

    // Only a declaration statement directly in the body declares the result of the method: a variable introduced by another construct holds the result of that construct.
    private static bool DeclaresResultLocal(BlockSyntax body)
        => body.Statements.OfType<LocalDeclarationStatementSyntax>()
                          .SelectMany(p => p.Declaration.Variables)
                          .Any(p => p.Identifier.ValueText == ResultName);

    // A return statement in a lambda or a local function returns from that function, not from the method.
    private static IEnumerable<ReturnStatementSyntax> GetReturnStatements(BlockSyntax body)
        => body.DescendantNodes(p => p is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
               .OfType<ReturnStatementSyntax>();

    private static bool IsResultName(ExpressionSyntax expression)
    {
        while (true)
        {
            switch (expression)
            {
                case ParenthesizedExpressionSyntax Parenthesized:
                    expression = Parenthesized.Expression;
                    break;
                case PostfixUnaryExpressionSyntax Postfix when Postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                    expression = Postfix.Operand;
                    break;
                default:
                    return expression is IdentifierNameSyntax Name && Name.Identifier.ValueText == ResultName;
            }
        }
    }
}
