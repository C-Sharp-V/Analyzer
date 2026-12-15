namespace CSharpV.Analyzers;

using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

/// <content>
/// Finds the members that an operation calls, explicitly or implicitly.
/// </content>
internal sealed partial class ThrowSearch
{
    private const string LockTypeName = "System.Threading.Lock";

    // A null method is a call with no known target, such as a delegate or function pointer invocation, or a call that Roslyn does not expose.
    private IEnumerable<IMethodSymbol?> GetCalledMethods(IOperation operation) => operation switch
    {
        IInvocationOperation Invocation => [Invocation.TargetMethod.MethodKind == MethodKind.DelegateInvoke ? null : Invocation.TargetMethod],
        IObjectCreationOperation Creation => OfMethods(Creation.Constructor),
        IFunctionPointerInvocationOperation or ITypeParameterObjectCreationOperation or IDynamicInvocationOperation or IDynamicObjectCreationOperation or IDynamicIndexerAccessOperation or IDynamicMemberReferenceOperation => [null],
        IPropertyReferenceOperation Property => GetAccessors(Property, Property.Property),
        IEventAssignmentOperation { EventReference: IEventReferenceOperation Reference } Assignment => OfMethods(Assignment.Adds ? Reference.Event.AddMethod : Reference.Event.RemoveMethod),
        IBinaryOperation Binary => GetBinaryMethods(Binary.OperatorKind, Binary.LeftOperand, Binary.RightOperand, Binary.OperatorMethod),
        IUnaryOperation Unary => IsDynamic(Unary.Operand) ? [null] : OfMethods(Unary.OperatorMethod),
        IIncrementOrDecrementOperation Increment => GetIncrementMethods(Increment),
        ICompoundAssignmentOperation Compound => [.. GetBinaryMethods(Compound.OperatorKind, Compound.Target, Compound.Value, Compound.OperatorMethod), .. OfMethods(Compound.InConversion.MethodSymbol, Compound.OutConversion.MethodSymbol)],
        IConversionOperation Conversion => GetConversionMethods(Conversion),
        ICoalesceOperation Coalesce => OfMethods(Coalesce.ValueConversion.MethodSymbol),
        IInterpolationOperation Interpolation => Interpolation.FormatString is null && IsFormattedWithoutCall(Interpolation.Expression) ? [] : [null],
        IForEachLoopOperation Loop => GetForEachMethods(Loop),
        IUsingOperation Using => GetDisposeMethods(Using.Resources),
        IUsingDeclarationOperation UsingDeclaration => GetDisposeMethods(UsingDeclaration.DeclarationGroup),
        IAwaitOperation Await => GetAwaitMethods(Await),
        ILockOperation Lock => GetLockMethods(Lock),
        _ => GetCalledMethodsChained(operation),
    };

    private IEnumerable<IMethodSymbol?> GetCalledMethodsChained(IOperation operation) => operation switch
    {
        IDeconstructionAssignmentOperation Deconstruction => GetDeconstructionMethods(Deconstruction),
        IRecursivePatternOperation Pattern => OfMethods(Pattern.DeconstructSymbol as IMethodSymbol),
        IListPatternOperation Pattern => OfMethods(GetReadMethod(Pattern.LengthSymbol), GetReadMethod(Pattern.IndexerSymbol)),
        ISlicePatternOperation Pattern => OfMethods(GetReadMethod(Pattern.SliceSymbol)),
        ITupleBinaryOperation Binary => IsPredefinedTuple(Binary.LeftOperand) && IsPredefinedTuple(Binary.RightOperand) ? [] : [null],
        ISpreadOperation Spread => Spread.Operand.Type is IArrayTypeSymbol ? OfMethods(Spread.ElementConversion.MethodSymbol) : [null],
        IWithOperation With => OfMethods(With.CloneMethod),
        IImplicitIndexerReferenceOperation Indexer => GetImplicitIndexerMethods(Indexer),
        ICollectionExpressionOperation Collection => OfMethods(Collection.ConstructMethod),
        { Syntax: FixedStatementSyntax Fixed } => GetFixedMethods(Fixed),
        _ => [],
    };

    private static IEnumerable<IMethodSymbol?> OfMethods(params IMethodSymbol?[] methods)
        => methods.Where(method => method is not null);

    // The symbol of a pattern is a property, an indexer or a method.
    private static IMethodSymbol? GetReadMethod(ISymbol? symbol)
        => symbol is IPropertySymbol Property ? Property.GetMethod : symbol as IMethodSymbol;

    // The type of an operand is the one that is compared. The conversions of its elements to this type are not exposed, so the type before the conversion is checked too.
    private static bool IsPredefinedTuple(IOperation operand)
        => HasPredefinedEquality(operand.Type) && (operand is not IConversionOperation Conversion || IsPredefinedTuple(Conversion.Operand));

    // The operators that compare the elements of tuples are not exposed, so only the types known to have no user-defined operator are treated as calling nothing.
    private static bool HasPredefinedEquality(ITypeSymbol? type) => GetUnderlyingType(type) switch
    {
        INamedTypeSymbol { IsTupleType: true } Tuple => Tuple.TupleElements.All(element => HasPredefinedEquality(element.Type)),
        ITypeSymbol Type => IsSimpleType(Type) || Type.SpecialType == SpecialType.System_Object,
        _ => false,
    };

    private IEnumerable<IMethodSymbol?> GetForEachMethods(IForEachLoopOperation loop)
    {
        CommonForEachStatementSyntax Statement = (CommonForEachStatementSyntax)loop.Syntax;
        ForEachStatementInfo Info = models.GetModel(Statement.SyntaxTree).GetForEachStatementInfo(Statement);

        return OfMethods(Info.GetEnumeratorMethod, Info.MoveNextMethod, Info.CurrentProperty?.GetMethod, Info.DisposeMethod, Info.ElementConversion.MethodSymbol);
    }

    private IEnumerable<IMethodSymbol?> GetDisposeMethods(IOperation resources)
        => resources is IVariableDeclarationGroupOperation Group
            ? Group.Declarations.SelectMany(declaration => declaration.Declarators).Select(declarator => GetDisposeMethod(declarator.Symbol.Type))
            : [resources.Type is ITypeSymbol Type ? GetDisposeMethod(Type) : null];

    // The Dispose method of a type that cannot be found is a call with no known target.
    private IMethodSymbol? GetDisposeMethod(ITypeSymbol type)
    {
        foreach (INamedTypeSymbol? Interface in new[] { types.Disposable, types.AsyncDisposable })
        {
            if (Interface?.GetMembers().OfType<IMethodSymbol>().FirstOrDefault() is not IMethodSymbol InterfaceMethod)
                continue;

            if (SymbolEqualityComparer.Default.Equals(type, Interface))
                return InterfaceMethod;

            if (type.FindImplementationForInterfaceMember(InterfaceMethod) is IMethodSymbol Implementation)
                return Implementation;
        }

        return type.GetMembers("Dispose").OfType<IMethodSymbol>().FirstOrDefault(method => method.Parameters.Length == 0);
    }

    private IEnumerable<IMethodSymbol?> GetAwaitMethods(IAwaitOperation operation)
    {
        AwaitExpressionSyntax Expression = (AwaitExpressionSyntax)operation.Syntax;
        AwaitExpressionInfo Info = models.GetModel(Expression.SyntaxTree).GetAwaitExpressionInfo(Expression);

        return Info.IsDynamic ? [null] : OfMethods(Info.GetAwaiterMethod, Info.IsCompletedProperty?.GetMethod, Info.GetResultMethod);
    }

    private IEnumerable<IMethodSymbol?> GetLockMethods(ILockOperation operation)
    {
        // Locking on a System.Threading.Lock enters a scope and disposes it, any other lock uses Monitor.
        if (operation.LockedValue.Type is INamedTypeSymbol LockType && LockType.ToDisplayString() == LockTypeName)
        {
            IMethodSymbol? EnterScope = LockType.GetMembers("EnterScope").OfType<IMethodSymbol>().FirstOrDefault();
            return EnterScope is not null ? OfMethods(EnterScope, GetDisposeMethod(EnterScope.ReturnType)) : [null];
        }

        return types.Monitor?.GetMembers().OfType<IMethodSymbol>().Where(method => method.Name is "Enter" or "Exit") ?? [null];
    }

    private List<IMethodSymbol?> GetDeconstructionMethods(IDeconstructionAssignmentOperation operation)
    {
        AssignmentExpressionSyntax Assignment = (AssignmentExpressionSyntax)operation.Syntax;
        List<IMethodSymbol?> MethodList = [];
        AddDeconstructionMethods(models.GetModel(Assignment.SyntaxTree).GetDeconstructionInfo(Assignment), MethodList);

        return MethodList;
    }

    private static void AddDeconstructionMethods(DeconstructionInfo info, List<IMethodSymbol?> methodList)
    {
        if (info.Method is not null)
            methodList.Add(info.Method);

        if (info.Conversion?.MethodSymbol is IMethodSymbol ConversionMethod)
            methodList.Add(ConversionMethod);

        foreach (DeconstructionInfo Nested in info.Nested)
            AddDeconstructionMethods(Nested, methodList);
    }

    private static IEnumerable<IMethodSymbol?> GetImplicitIndexerMethods(IImplicitIndexerReferenceOperation operation)
    {
        IMethodSymbol? Length = ((IPropertySymbol)operation.LengthSymbol).GetMethod;

        return operation.IndexerSymbol is IPropertySymbol Indexer
            ? OfMethods([Length, .. GetAccessors(operation, Indexer)])
            : OfMethods(Length, (IMethodSymbol)operation.IndexerSymbol);
    }

    // A property that returns a reference has no setter: assigning it calls the getter.
    private static IEnumerable<IMethodSymbol?> GetAccessors(IOperation reference, IPropertySymbol property)
        => IsReadAndWritten(reference) ? OfMethods(property.GetMethod, property.SetMethod) :
           IsWritten(reference) ? OfMethods(property.SetMethod ?? property.GetMethod) :
           OfMethods(property.GetMethod);

    private static bool IsReadAndWritten(IOperation reference) => reference.Parent switch
    {
        IIncrementOrDecrementOperation => true,
        ICompoundAssignmentOperation Compound => Compound.Target == reference,
        ICoalesceAssignmentOperation Coalesce => Coalesce.Target == reference,
        _ => false,
    };

    private static bool IsWritten(IOperation reference)
    {
        // An element of the tuple on the left side of a deconstruction is assigned.
        IOperation Target = reference;

        while (Target.Parent is ITupleOperation Tuple)
            Target = Tuple;

        return Target.Parent switch
        {
            ISimpleAssignmentOperation Assignment => Assignment.Target == Target,
            IDeconstructionAssignmentOperation Deconstruction => Deconstruction.Target == Target,
            _ => false,
        };
    }
}
