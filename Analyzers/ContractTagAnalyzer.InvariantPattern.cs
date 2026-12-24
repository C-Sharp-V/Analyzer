namespace CSharpV.Analyzers;

using System.Linq;
using CSharpV.StrykerTools;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Operations;

/// <content>
/// Finds the state that the patterns and the indexes of an invariant read without naming it.
/// </content>
public sealed partial class ContractTagAnalyzer
{
    private static bool IsMutableImplicitRead(IOperation operation, InvariantScope scope, out LocalizableString kind, out string name)
    {
        switch (operation)
        {
            case IRecursivePatternOperation { DeconstructSymbol: IMethodSymbol { IsStatic: false } Deconstruct } Pattern when IsMatchedWithThis(Pattern):
                (kind, name) = (MemberKind(nameof(Resources.MemberKindMethod)), Deconstruct.Name);
                return !IsAllowedDeconstruct(Deconstruct, scope);

            case IListPatternOperation Pattern when IsMatchedWithThis(Pattern):
            case IImplicitIndexerReferenceOperation Reference when IsThis(Reference.Instance):
                (kind, name) = (MemberKind(nameof(Resources.MemberKindIndexer)), SyntaxFacts.GetText(SyntaxKind.ThisKeyword));
                return true;

            default:
                (kind, name) = (MemberKind(nameof(Resources.MemberKindMember)), string.None);
                return false;
        }
    }

    // The method that the compiler gives to a record reads the properties named after its parameters.
    private static bool IsAllowedDeconstruct(IMethodSymbol deconstruct, InvariantScope scope)
        => deconstruct.IsImplicitlyDeclared &&
           deconstruct.Parameters.SelectMany(parameter => deconstruct.ContainingType.GetMembers(parameter.Name))
                                 .OfType<IPropertySymbol>()
                                 .All(property => IsAllowedProperty(property, scope));

    // The instance of a member in a property pattern is the value matched with the pattern.
    private static IPatternOperation GetEnclosingPattern(IOperation operation)
    {
        IOperation Current = operation;

        while (true)
        {
            // ! An instance reference to the input of a pattern is always the instance of a member in a property pattern.
            Current = Current.Parent!;

            if (Current is IPatternOperation PatternOperation)
                return PatternOperation;
        }
    }

    // A pattern nested in another one is matched with a member of the value, unless the outer pattern only combines or negates patterns.
    private static bool IsMatchedWithThis(IPatternOperation pattern)
    {
        IOperation Current = pattern;

        while (true)
        {
            // ! A pattern is never the root of an operation tree: it is always part of an expression, a case clause or another pattern.
            Current = Current.Parent!;

            if (Current is IIsPatternOperation IsPattern)
                return IsThis(IsPattern.Value);

            if (Current is ISwitchExpressionArmOperation { Parent: ISwitchExpressionOperation Switch })
                return IsThis(Switch.Value);

            if (Current is not IBinaryPatternOperation and not INegatedPatternOperation)
                return false;
        }
    }
}
