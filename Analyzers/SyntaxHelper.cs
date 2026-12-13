namespace CSharpV.Analyzers;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Provides tools for syntax nodes.
/// </summary>
internal static class SyntaxHelper
{
    /// <summary>
    /// Removes the parentheses and the null-forgiving operators around an expression.
    /// </summary>
    /// <param name="expression">The expression.</param>
    /// <returns>The expression inside.</returns>
    public static ExpressionSyntax Unwrap(ExpressionSyntax expression)
    {
        ExpressionSyntax Result = expression;

        while (true)
        {
            switch (Result)
            {
                case ParenthesizedExpressionSyntax Parenthesized:
                    Result = Parenthesized.Expression;
                    break;
                case PostfixUnaryExpressionSyntax Postfix when Postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                    Result = Postfix.Operand;
                    break;
                default:
                    return Result;
            }
        }
    }
}
