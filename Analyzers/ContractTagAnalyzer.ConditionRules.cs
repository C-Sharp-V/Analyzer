namespace CSharpV.Analyzers;

using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

/// <content>
/// Checks the rules of condition validity on a bound condition.
/// </content>
public sealed partial class ContractTagAnalyzer
{
    private const string UnassignedOutParameterId = "CS0269";

    private static bool IsValidCondition(SemanticModel model, ContractCondition condition, ExpressionSyntax expression, CancellationToken cancellationToken)
    {
        // ! The expression is the initializer of the local declaration that BindConditions puts in the body of the method, the constructor or the synthetic method where the condition is bound.
        BaseMethodDeclarationSyntax Method = expression.FirstAncestorOrSelf<BaseMethodDeclarationSyntax>()!;

        // ! The declared symbol is always a method symbol, even if it represents something invalid.
        IMethodSymbol MethodSymbol = model.GetDeclaredSymbol(Method, cancellationToken)!;

        IOperation Operation = GetConditionOperation(model, expression, cancellationToken);
        bool IsConstructorPrecondition = condition.Member.Kind == CodeMemberKind.Constructor && !condition.IsPostcondition;

        return !HasBindingError(model, expression, condition.IsPostcondition, cancellationToken) &&
               !UsesVariableMissingOnEntry(model, expression, cancellationToken) &&
               !expression.DescendantNodesAndSelf().Any(node => HasSideEffect(node) || node is BaseExpressionSyntax) &&
               !ReferencesInaccessibleSymbol(model, expression, MethodSymbol, condition.Member.Symbol, condition.IsPostcondition, cancellationToken) &&
               !AccessesProtectedMemberOutsideThis(Operation) &&
               !(IsConstructorPrecondition && UsesThis(Operation));
    }

    private static IOperation GetConditionOperation(SemanticModel model, ExpressionSyntax expression, CancellationToken cancellationToken)
    {
        // The operation is taken from the initializer clause, because an expression in parentheses or in checked() has no operation of its own.
        // ! expression.Parent is always the EqualsValueClauseSyntax that BindConditions creates.
        EqualsValueClauseSyntax Clause = (EqualsValueClauseSyntax)expression.Parent!;

        // ! GetOperation on that clause always returns an operation.
        return model.GetOperation(Clause, cancellationToken)!;
    }

    // The object does not exist when the client checks the precondition of a constructor, so the condition cannot use this, explicitly or implicitly.
    private static bool UsesThis(IOperation operation)
        => operation.DescendantsAndSelf().Any(item => item is IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance });

    private static bool HasBindingError(SemanticModel model, ExpressionSyntax expression, bool isPostcondition, CancellationToken cancellationToken)
    {
        // ! The statement is always within the local declaration.
        LocalDeclarationStatementSyntax Statement = expression.FirstAncestorOrSelf<LocalDeclarationStatementSyntax>()!;

        // In a postcondition, out parameters are assigned, but the compiler sees them at the beginning of the method body.
        return model.GetDiagnostics(Statement.Span, cancellationToken).Any(diagnostic =>
            diagnostic.Severity == DiagnosticSeverity.Error &&
            !(isPostcondition && diagnostic.Id == UnassignedOutParameterId));
    }

    private static bool HasSideEffect(SyntaxNode node) => node switch
    {
        AssignmentExpressionSyntax => true,
        PrefixUnaryExpressionSyntax Prefix => Prefix.IsKind(SyntaxKind.PreIncrementExpression) || Prefix.IsKind(SyntaxKind.PreDecrementExpression),
        PostfixUnaryExpressionSyntax Postfix => Postfix.IsKind(SyntaxKind.PostIncrementExpression) || Postfix.IsKind(SyntaxKind.PostDecrementExpression),
        AwaitExpressionSyntax or ThrowExpressionSyntax or StackAllocArrayCreationExpressionSyntax or ImplicitStackAllocArrayCreationExpressionSyntax => true,
        ArgumentSyntax Argument => Argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword) || Argument.RefKindKeyword.IsKind(SyntaxKind.RefKeyword),
        _ => false,
    };

    // The out parameters are those of the method where the condition is bound, and the accessibility is checked against the code member.
    private static bool ReferencesInaccessibleSymbol(SemanticModel model, ExpressionSyntax expression, IMethodSymbol boundMethod, IMethodSymbol member, bool isPostcondition, CancellationToken cancellationToken)
    {
        foreach (SyntaxNode Node in expression.DescendantNodesAndSelf())
        {
            ISymbol? Symbol = model.GetSymbolInfo(Node, cancellationToken).Symbol;

            if (Symbol is IParameterSymbol { RefKind: RefKind.Out } Parameter && !isPostcondition && SymbolEqualityComparer.Default.Equals(Parameter.ContainingSymbol, boundMethod))
                return true;

            if (Symbol is not null && !IsAccessibleToClients(Symbol, member))
                return true;
        }

        return false;
    }

    private static bool IsAccessibleToClients(ISymbol symbol, IMethodSymbol method) => symbol switch
    {
        ITypeSymbol Type => IsTypeAccessibleToClients(Type, method),
        IMethodSymbol { MethodKind: MethodKind.AnonymousFunction or MethodKind.LocalFunction } => true,
        IMethodSymbol Method => IsMemberAccessibleToClients(Method.ReducedFrom ?? Method, method) && Method.TypeArguments.All(type => IsTypeAccessibleToClients(type, method)),
        IFieldSymbol or IPropertySymbol or IEventSymbol => IsMemberAccessibleToClients(symbol, method),
        _ => true,
    };

    private static bool IsMemberAccessibleToClients(ISymbol member, IMethodSymbol method)
        => member.ContainingType is { IsAnonymousType: true } || AccessibilityHelper.IsAtLeastAsAccessible(member, method);

    private static bool IsTypeAccessibleToClients(ITypeSymbol type, IMethodSymbol method) => type switch
    {
        IArrayTypeSymbol Array => IsTypeAccessibleToClients(Array.ElementType, method),
        IPointerTypeSymbol Pointer => IsTypeAccessibleToClients(Pointer.PointedAtType, method),
        INamedTypeSymbol { IsAnonymousType: true } => true,
        INamedTypeSymbol NamedType => AccessibilityHelper.IsAtLeastAsAccessible(NamedType, method) && NamedType.TypeArguments.All(argument => IsTypeAccessibleToClients(argument, method)),
        _ => true,
    };

    private static bool AccessesProtectedMemberOutsideThis(IOperation operation)
    {
        foreach (IOperation Item in operation.DescendantsAndSelf())
        {
            ISymbol? Member = Item switch
            {
                IMemberReferenceOperation Reference => Reference.Member,
                IInvocationOperation Invocation => Invocation.TargetMethod,
                _ => null,
            };

            IOperation? Instance = Item switch
            {
                IMemberReferenceOperation Reference => Reference.Instance,
                IInvocationOperation Invocation => Invocation.Instance,
                _ => null,
            };

            if (Member is { IsStatic: false, DeclaredAccessibility: Accessibility.Protected or Accessibility.ProtectedOrInternal or Accessibility.ProtectedAndInternal } &&
                Instance is not IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance })
            {
                return true;
            }
        }

        return false;
    }
}
