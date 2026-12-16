namespace CSharpV.Analyzers;

using System.Collections.Generic;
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
               !UsesInaccessibleMember(Operation, condition.Member.Symbol) &&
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
        => GetEvaluatedOperations(operation).Exists(item => item is IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance });

    // The argument of nameof is not evaluated: its value is a constant.
    private static List<IOperation> GetEvaluatedOperations(IOperation operation)
    {
        List<IOperation> Result = [];
        Stack<IOperation> PendingStack = new([operation]);

        while (PendingStack.Count > 0)
        {
            IOperation Item = PendingStack.Pop();
            Result.Add(Item);

            if (Item is not INameOfOperation)
                foreach (IOperation Child in Item.ChildOperations)
                    PendingStack.Push(Child);
        }

        return Result;
    }

    private static bool HasBindingError(SemanticModel model, ExpressionSyntax expression, bool isPostcondition, CancellationToken cancellationToken)
    {
        // ! The statement is always within the local declaration.
        LocalDeclarationStatementSyntax Statement = expression.FirstAncestorOrSelf<LocalDeclarationStatementSyntax>()!;

        // The default severity is used because the options of the project can promote a warning to an error.
        return model.GetDiagnostics(Statement.Span, cancellationToken).Any(diagnostic =>
            diagnostic.DefaultSeverity == DiagnosticSeverity.Error &&
            !(isPostcondition && IsUnassignedStateOnEntry(model, diagnostic, cancellationToken)));
    }

    // The out parameters and the structure that a constructor creates are assigned when a postcondition is checked, but not a local declared in the condition, such as a pattern variable.
    // Other variables, such as parameters that are not out and range variables, are always assigned.
    private static bool IsUnassignedStateOnEntry(SemanticModel model, Diagnostic diagnostic, CancellationToken cancellationToken)
    {
        if (!UnassignedStateIds.Contains(diagnostic.Id))
            return false;

        SyntaxNode Node = model.SyntaxTree.GetRoot(cancellationToken).FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
        ISymbol? Variable = model.GetSymbolInfo(GetAccessedVariable(Node), cancellationToken).Symbol;

        return Variable is not ILocalSymbol;
    }

    // The compiler reports these errors on the variable, or on the whole member access whose leftmost part is the variable.
    private static SyntaxNode GetAccessedVariable(SyntaxNode node)
    {
        SyntaxNode Current = node;

        while (Current is MemberAccessExpressionSyntax Access)
            Current = Access.Expression;

        return Current;
    }

    private static bool HasSideEffect(SyntaxNode node) => node switch
    {
        AssignmentExpressionSyntax Assignment => !IsMemberInitializer(Assignment),
        PrefixUnaryExpressionSyntax Prefix => Prefix.IsKind(SyntaxKind.PreIncrementExpression) || Prefix.IsKind(SyntaxKind.PreDecrementExpression),
        PostfixUnaryExpressionSyntax Postfix => Postfix.IsKind(SyntaxKind.PostIncrementExpression) || Postfix.IsKind(SyntaxKind.PostDecrementExpression),
        AwaitExpressionSyntax or ThrowExpressionSyntax or StackAllocArrayCreationExpressionSyntax or ImplicitStackAllocArrayCreationExpressionSyntax => true,
        ArgumentSyntax Argument => Argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword) || Argument.RefKindKeyword.IsKind(SyntaxKind.RefKeyword),
        _ => false,
    };

    // An object initializer or a with expression sets the members of a new object. A nested initializer without new changes the object that the member already has.
    private static bool IsMemberInitializer(AssignmentExpressionSyntax assignment)
        => assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) &&
           assignment.Parent is InitializerExpressionSyntax Initializer &&
           (Initializer.IsKind(SyntaxKind.ObjectInitializerExpression) || Initializer.IsKind(SyntaxKind.WithInitializerExpression)) &&
           assignment.Right is not InitializerExpressionSyntax;

    // The out parameters are those of the method where the condition is bound, and the accessibility is checked against the code member.
    // A parameter of another constructor is that of the primary constructor, which the type keeps as a private state.
    private static bool ReferencesInaccessibleSymbol(SemanticModel model, ExpressionSyntax expression, IMethodSymbol boundMethod, IMethodSymbol member, bool isPostcondition, CancellationToken cancellationToken)
    {
        foreach (SyntaxNode Node in expression.DescendantNodesAndSelf())
        {
            ISymbol? Symbol = model.GetSymbolInfo(Node, cancellationToken).Symbol;

            if (Symbol is IParameterSymbol { RefKind: RefKind.Out } Parameter && !isPostcondition && SymbolEqualityComparer.Default.Equals(Parameter.ContainingSymbol, boundMethod))
                return true;

            if (Symbol is IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor } Constructor } &&
                !SymbolEqualityComparer.Default.Equals(Constructor, boundMethod) &&
                !AccessibilityHelper.ArePrivateMembersAccessible(Constructor.ContainingType, member))
            {
                return true;
            }

            if (Symbol is not null && !IsAccessibleToClients(Symbol, member))
                return true;
        }

        return false;
    }

    private static bool IsAccessibleToClients(ISymbol symbol, IMethodSymbol method) => symbol switch
    {
        ITypeSymbol Type => IsTypeAccessibleToClients(Type, method),
        IMethodSymbol { MethodKind: MethodKind.AnonymousFunction or MethodKind.LocalFunction } => true,
        IMethodSymbol Method => IsMethodAccessibleToClients(Method, method) && Method.TypeArguments.All(type => IsTypeAccessibleToClients(type, method)),
        IFieldSymbol or IPropertySymbol or IEventSymbol => IsMemberAccessibleToClients(symbol, method),
        _ => true,
    };

    // An extension method called as an instance method is checked as it is declared.
    // Stryker disable once NullCoalescing : a reduced extension method has the same accessibility and containing type as the method it is reduced from.
    private static bool IsMethodAccessibleToClients(IMethodSymbol member, IMethodSymbol method)
        => IsMemberAccessibleToClients(member.ReducedFrom ?? member, method);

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

    // These uses of a member are not those of a name: the accessor of a property, the value of an event, which only its type can read, and the method that a query clause calls.
    private static bool UsesInaccessibleMember(IOperation operation, IMethodSymbol method)
        => GetEvaluatedOperations(operation).Exists(item => item switch
        {
            IPropertyReferenceOperation Reference => GetUsedAccessor(Reference) is IMethodSymbol Accessor && !IsMemberAccessibleToClients(Accessor, method),
            IEventReferenceOperation Reference => !AccessibilityHelper.ArePrivateMembersAccessible(Reference.Event.ContainingType, method),
            IInvocationOperation Invocation => !IsAccessibleToClients(Invocation.TargetMethod, method),
            _ => false,
        });

    // A condition only sets the properties of member initializers. An overriding property can inherit one of its accessors.
    private static IMethodSymbol? GetUsedAccessor(IPropertyReferenceOperation reference)
    {
        bool IsSet = reference.Parent is ISimpleAssignmentOperation Assignment && Assignment.Target == reference;

        for (IPropertySymbol? Property = reference.Property; Property is not null; Property = Property.OverriddenProperty)
            if ((IsSet ? Property.SetMethod : Property.GetMethod) is IMethodSymbol Accessor)
                return Accessor;

        return null;
    }

    private static bool AccessesProtectedMemberOutsideThis(IOperation operation)
        => AccessesProtectedSymbolOutsideThis(operation) ||
           GetEvaluatedOperations(operation).OfType<IPropertyReferenceOperation>().Any(reference => IsProtectedOutsideThis(GetUsedAccessor(reference), reference.Instance));

    private static bool IsProtectedOutsideThis(ISymbol? member, IOperation? instance)
        => member is { IsStatic: false, DeclaredAccessibility: Accessibility.Protected or Accessibility.ProtectedOrInternal or Accessibility.ProtectedAndInternal } &&
           instance is not IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance };

    private static bool AccessesProtectedSymbolOutsideThis(IOperation operation)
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

            if (IsProtectedOutsideThis(Member, Instance))
                return true;
        }

        return false;
    }
}
