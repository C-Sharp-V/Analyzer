namespace CSharpV.Analyzers;

using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

/// <summary>
/// Checks the rules of condition validity on a bound condition.
/// </summary>
public sealed partial class ContractTagAnalyzer
{
    private const string UnassignedOutParameterId = "CS0269";

    private static bool IsValidCondition(SemanticModel model, ContractCondition condition, ExpressionSyntax expression, CancellationToken cancellationToken)
    {
        // ! The expression is the initializer of the local declaration that BindConditions puts in the body of the method that has the condition.
        MethodDeclarationSyntax Method = expression.FirstAncestorOrSelf<MethodDeclarationSyntax>()!;

        // ! The declared symbol is always a method symbol, even if it represents something invalid.
        IMethodSymbol MethodSymbol = model.GetDeclaredSymbol(Method, cancellationToken)!;

        return !HasBindingError(model, condition, expression, cancellationToken) &&
               !expression.DescendantNodesAndSelf().Any(node => HasSideEffect(node) || node is BaseExpressionSyntax) &&
               !ReferencesInaccessibleSymbol(model, expression, MethodSymbol, condition.IsPostcondition, cancellationToken) &&
               !AccessesProtectedMemberOutsideThis(model, expression, cancellationToken);
    }

    private static bool HasBindingError(SemanticModel model, ContractCondition condition, ExpressionSyntax expression, CancellationToken cancellationToken)
    {
        // ! The statement is always within the local declaration.
        LocalDeclarationStatementSyntax Statement = expression.FirstAncestorOrSelf<LocalDeclarationStatementSyntax>()!;

        // In a postcondition, out parameters are assigned, but the compiler sees them at the beginning of the method body.
        return model.GetDiagnostics(Statement.Span, cancellationToken).Any(diagnostic =>
            diagnostic.Severity == DiagnosticSeverity.Error &&
            !(condition.IsPostcondition && diagnostic.Id == UnassignedOutParameterId));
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

    private static bool ReferencesInaccessibleSymbol(SemanticModel model, ExpressionSyntax expression, IMethodSymbol method, bool isPostcondition, CancellationToken cancellationToken)
    {
        foreach (SyntaxNode Node in expression.DescendantNodesAndSelf())
        {
            ISymbol? Symbol = model.GetSymbolInfo(Node, cancellationToken).Symbol;

            if (Symbol is IParameterSymbol { RefKind: RefKind.Out } Parameter && !isPostcondition && SymbolEqualityComparer.Default.Equals(Parameter.ContainingSymbol, method))
                return true;

            if (Symbol is not null && !IsAccessibleToClients(Symbol, method))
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

    private static bool AccessesProtectedMemberOutsideThis(SemanticModel model, ExpressionSyntax expression, CancellationToken cancellationToken)
    {
        // The operation is taken from the initializer clause, because an expression in parentheses or in checked() has no operation of its own.
        // ! expression.Parent is always the EqualsValueClauseSyntax that BindConditions creates.
        EqualsValueClauseSyntax Clause = (EqualsValueClauseSyntax)expression.Parent!;

        // ! GetOperation on that clause always returns an operation.
        IOperation Operation = model.GetOperation(Clause, cancellationToken)!;

        foreach (IOperation Item in Operation.DescendantsAndSelf())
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
