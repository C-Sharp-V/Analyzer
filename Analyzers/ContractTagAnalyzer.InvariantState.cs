namespace CSharpV.Analyzers;

using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <content>
/// Finds the mutable state that an invariant can read: the state that only its assembly can write, and the members whose body reads only allowed state.
/// </content>
public sealed partial class ContractTagAnalyzer
{
    private static bool IsAllowedField(IFieldSymbol field, InvariantScope scope)
        => field.IsConst || field.IsReadOnly || (IsDeclaredInClass(field, scope) && !GuardedState.IsWritableFromOtherAssemblies(scope.Type, field));

    private static bool IsAllowedProperty(IPropertySymbol property, InvariantScope scope)
        => IsImmutableProperty(property, scope) || IsGuardedProperty(property, scope) || HasAllowedBody(property, scope);

    // The members that change the state of a base class keep the invariants of the base class only.
    private static bool IsDeclaredInClass(ISymbol member, InvariantScope scope)
        => !member.IsStatic && scope.Type.TypeKind == TypeKind.Class && SymbolEqualityComparer.Default.Equals(member.ContainingType, scope.Type);

    private static bool IsGuardedProperty(IPropertySymbol property, InvariantScope scope)
        => property is { SetMethod: IMethodSymbol Setter, IsVirtual: false, IsAbstract: false, IsOverride: false } &&
           IsDeclaredInClass(property, scope) &&
           property.DeclaringSyntaxReferences is [SyntaxReference Reference] &&
           Reference.GetSyntax(scope.CancellationToken) is PropertyDeclarationSyntax { AccessorList: AccessorListSyntax AccessorList } &&
           AccessorList.Accessors.All(accessor => accessor.Body is null && accessor.ExpressionBody is null) &&
           !GuardedState.IsWritableFromOtherAssemblies(scope.Type, Setter);

    // A member that uses itself is examined once, and is accepted if the rest of its body is.
    private static bool HasAllowedBody(ISymbol member, InvariantScope scope)
        => !member.IsStatic &&
           !CanBeOverridden(member, scope.Type.IsSealed) &&
           SymbolEqualityComparer.Default.Equals(member.ContainingAssembly, scope.Type.ContainingAssembly) &&
           !GuardedState.ImplementsInterface(scope.Type, member) &&
           (!scope.TryVisit(member) || ReadsOnlyAllowedState(member, scope));

    private static bool ReadsOnlyAllowedState(ISymbol member, InvariantScope scope)
        => GetSingleExpressionBody(member, scope) is SyntaxNode Body &&
           !Body.DescendantNodes().Any(HasSideEffect) &&
           scope.GetOperation(Body) is IOperation Operation &&
           !TryFindMutableMember(Operation, scope, out _, out _);

    // The expression body of a property, of its get accessor or of a method that returns a value, or its block if it is a single return statement.
    private static SyntaxNode? GetSingleExpressionBody(ISymbol member, InvariantScope scope)
    {
        ISymbol CodeMember = member switch
        {
            IPropertySymbol { PartialImplementationPart: IPropertySymbol Implementation } => Implementation,
            IMethodSymbol { PartialImplementationPart: IMethodSymbol Implementation } => Implementation,
            _ => member,
        };

        return CodeMember.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax(scope.CancellationToken)).FirstOrDefault() switch
        {
            PropertyDeclarationSyntax { ExpressionBody: ArrowExpressionClauseSyntax Arrow } => Arrow,
            PropertyDeclarationSyntax { AccessorList: AccessorListSyntax AccessorList } => GetAccessorBody(AccessorList),
            MethodDeclarationSyntax Method when member is IMethodSymbol { ReturnsVoid: false } => GetSingleExpression(Method.ExpressionBody, Method.Body),
            _ => null,
        };
    }

    private static SyntaxNode? GetAccessorBody(AccessorListSyntax accessorList)
        => accessorList.Accessors.FirstOrDefault(accessor => accessor.IsKind(SyntaxKind.GetAccessorDeclaration)) is AccessorDeclarationSyntax Getter
            ? GetSingleExpression(Getter.ExpressionBody, Getter.Body)
            : null;

    private static SyntaxNode? GetSingleExpression(ArrowExpressionClauseSyntax? expressionBody, BlockSyntax? body)
        => expressionBody ?? (body is { Statements: [ReturnStatementSyntax] } ? body : (SyntaxNode?)null);
}
