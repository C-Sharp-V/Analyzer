namespace CSharpV.Analyzers;

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using CSharpV.StrykerTools;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

/// <content>
/// Checks the <c>old</c> operator in postconditions, and reports an operator whose value is always the same as the value of its operand (CSV2016).
/// </content>
public sealed partial class ContractTagAnalyzer
{
    private const string OldKeyword = "old";
    private const string PostconditionFeature = "csharpv-postcondition";
    private const string PostconditionFeatureValue = "true";

    // The kinds that the C#V compiler adds, which the official Roslyn packages that the analyzer is compiled against don't name.
    private const SyntaxKind ResultExpressionKind = (SyntaxKind)9500;
    private const SyntaxKind OldExpressionKind = (SyntaxKind)9502;

    // With this feature, the C#V compiler parses an expression as the condition of a postcondition, where result and old are keywords. Roslyn ignores it.
    private static ParseOptions GetPostconditionOptions(ParseOptions options)
        => options.WithFeatures(options.Features.ToImmutableDictionary().SetItem(PostconditionFeature, PostconditionFeatureValue));

    private static IEnumerable<PrefixUnaryExpressionSyntax> GetOldOperators(SyntaxNode node)
        => node.DescendantNodesAndSelf().OfType<PrefixUnaryExpressionSyntax>().Where(prefix => prefix.IsKind(OldExpressionKind));

    // The return value and the value of old e do not exist on entry. These uses are checked before result is replaced, since old ret would bind without error.
    private static bool HasInvalidOldOperand(ExpressionSyntax expression)
        => GetOldOperators(expression).Any(old => old.Operand.DescendantNodesAndSelf().Any(node => node.IsKind(ResultExpressionKind) || node.IsKind(OldExpressionKind)));

    // The operand of old cannot use an out parameter, which is not assigned on entry, or a variable declared in the condition outside the operand, unlike a variable declared in the operand itself.
    // The compiler reports an unassigned out parameter only where it is first used, which can be outside the operand, so the symbols are checked instead.
    private static bool UsesVariableMissingOnEntry(SemanticModel model, ExpressionSyntax expression, CancellationToken cancellationToken)
        => GetOldOperators(expression).Any(old => old.Operand.DescendantNodesAndSelf().Any(node => IsMissingOnEntry(model.GetSymbolInfo(node, cancellationToken).Symbol, expression, old.Operand)));

    private static bool IsMissingOnEntry(ISymbol? symbol, ExpressionSyntax expression, ExpressionSyntax operand)
        => symbol is IParameterSymbol { RefKind: RefKind.Out } ||
           (symbol is ILocalSymbol or IParameterSymbol or IRangeVariableSymbol &&
            symbol.DeclaringSyntaxReferences.Any(reference => reference.SyntaxTree == expression.SyntaxTree && expression.Span.Contains(reference.Span) && !operand.Span.Contains(reference.Span)));

    // A partial definition has no body, and is an iterator if its implementation is. Since Roslyn 5.12, the definition says so itself.
    private static bool IsIterator(IMethodSymbol method)
#if ROSLYN_5_12
        => method.IsIterator;
#else
        => (method.PartialImplementationPart ?? method).IsIterator;
#endif

    private static void ReportSameOldValues(SemanticModelAnalysisContext context, SemanticModel model, ContractCondition condition, ExpressionSyntax boundExpression, bool isIterator)
    {
        // The parameters of the code member are those of the method where the condition is bound, which encloses the declaration of the condition.
        int DeclarationStart = boundExpression.Ancestors().OfType<LocalDeclarationStatementSyntax>().Select(statement => statement.SpanStart).FirstItem();
        ISymbol? BoundMethod = model.GetEnclosingSymbol(DeclarationStart, context.CancellationToken);

        // Replacing result does not change the operators, so those of the bound expression are in the same order as those of the condition as written, whose text the message shows.
        List<PrefixUnaryExpressionSyntax> WrittenList = [.. GetOldOperators(condition.Expression)];
        List<PrefixUnaryExpressionSyntax> BoundList = [.. GetOldOperators(boundExpression)];

        for (int i = 0; i < BoundList.Count; i++)
        {
            IOperation? Operation = model.GetOperation(BoundList[i], context.CancellationToken);

            if (GetSameValueReason(Operation, BoundMethod, isIterator) is string ReasonName)
                ReportSameOldValue(context, condition, WrittenList[i], ReasonName);
        }
    }

    // Only the operand as a whole is considered: in p.Count or this.Count, the object can change.
    private static string? GetSameValueReason(IOperation? operation, ISymbol? boundMethod, bool isIterator) => operation switch
    {
        IUnaryOperation { Operand.ConstantValue.HasValue: true } => nameof(Resources.OldReasonConstant),
        IUnaryOperation { Operand: IParameterReferenceOperation { Parameter: { RefKind: RefKind.None } Parameter } } when SymbolEqualityComparer.Default.Equals(Parameter.ContainingSymbol, boundMethod) => nameof(Resources.OldReasonParameter),
        IUnaryOperation { Operand: IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance, Type.IsReferenceType: true } } => nameof(Resources.OldReasonThis),
        _ => isIterator ? nameof(Resources.OldReasonIterator) : null,
    };

    private static void ReportSameOldValue(SemanticModelAnalysisContext context, ContractCondition condition, PrefixUnaryExpressionSyntax old, string reasonName)
        => context.ReportDiagnostic(Diagnostic.Create(Descriptors.SameOldValue, condition.Attribute.GetLocation(), old.ToString(), condition.Text, old.Operand.ToString(), LocalizedText.Create(reasonName)));
}
