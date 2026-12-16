namespace CSharpV.Analyzers;

using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <content>
/// Recognizes the conditions that use an operator of the C#V compiler that the compiler hosting the analyzer does not know.
/// </content>
public sealed partial class ContractTagAnalyzer
{
    private const string ImpliesKeyword = "implies";

    // The kinds that the C#V compiler adds, which the official Roslyn packages that the analyzer is compiled against don't name.
    private const SyntaxKind OldKeywordKind = (SyntaxKind)8464;
    private const SyntaxKind ImpliesKeywordKind = (SyntaxKind)8465;

    // The host is the same for the whole process. In an editor, it is the editor's own copy of Roslyn, even for a project built with the C#V compiler.
    private static readonly bool IsOldKnown = SyntaxFacts.GetText(OldKeywordKind) == OldKeyword;
    private static readonly bool IsImpliesKnown = SyntaxFacts.GetText(ImpliesKeywordKind) == ImpliesKeyword;

    // The absence of a syntax error does not mean that the host knows the operator: Roslyn parses (a) implies (b) as a cast, and old (x) as a call.
    // A variable called result or old is invalid in a postcondition with any host, so such a condition is checked even if the host does not know the old operator.
    private static bool UsesUnknownOperator(ExpressionSyntax expression, bool isPostcondition)
        => UsesUnknownImplies(expression) || (isPostcondition && UsesUnknownOld(expression) && !DeclaresKeywordVariable(expression));

    private static bool UsesUnknownImplies(ExpressionSyntax expression)
    {
        // Use &= instead of && to improve code coverage. Depending on the project IsImpliesKnown is always true or always false.
        bool Result = !IsImpliesKnown;
        Result &= HasIdentifier(expression, ImpliesKeyword);
        return Result;
    }

    private static bool UsesUnknownOld(ExpressionSyntax expression)
    {
        // Use &= instead of && to improve code coverage. Depending on the project IsOldKnown is always true or always false.
        bool Result = !IsOldKnown;
        Result &= HasIdentifier(expression, OldKeyword);
        return Result;
    }

    // The text that the parser of the host skips after a syntax error is in the trivia.
    private static bool HasIdentifier(ExpressionSyntax expression, string name)
        => expression.DescendantTokens(descendIntoTrivia: true).Any(token => token.IsKind(SyntaxKind.IdentifierToken) && token.Text == name);
}
