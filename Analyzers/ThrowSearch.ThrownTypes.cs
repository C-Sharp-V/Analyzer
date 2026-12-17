namespace CSharpV.Analyzers;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

/// <content>
/// Finds the exceptions that an operation can throw by itself, without calling a member.
/// </content>
internal sealed partial class ThrowSearch
{
    private const string RangeTypeName = "System.Range";

    private IEnumerable<ITypeSymbol> GetThrownTypes(IOperation operation)
    {
        if (operation is IThrowOperation ThrowOperation && types.Exception is not null && ThrownType.Get(ThrowOperation, models, types.Exception) is ITypeSymbol Thrown)
            yield return Thrown;

        foreach (INamedTypeSymbol? Type in GetOperationExceptions(operation))
            if (Type is not null)
                yield return Type;

        if (GetInitializedType(operation) is INamedTypeSymbol InitializedType && HasTypeInitializer(InitializedType) && types.TypeInitialization is not null)
            yield return types.TypeInitialization;
    }

    private INamedTypeSymbol?[] GetOperationExceptions(IOperation operation) => operation switch
    {
        IBinaryOperation Binary => GetArithmeticExceptions(Binary.OperatorKind, Binary.LeftOperand, Binary.RightOperand, Binary.IsChecked, Binary.OperatorMethod),
        ICompoundAssignmentOperation Compound => GetArithmeticExceptions(Compound.OperatorKind, Compound.Target, Compound.Value, Compound.IsChecked, Compound.OperatorMethod),
        IUnaryOperation { OperatorKind: UnaryOperatorKind.Hat } Unary => IsConstant(Unary.Operand, value => value >= 0) ? [] : [types.ArgumentOutOfRange],
        IUnaryOperation Unary => Unary.IsChecked ? [types.Overflow] : [],
        IIncrementOrDecrementOperation Increment => Increment.IsChecked || IsDecimal(Increment.Target.Type) ? [types.Overflow] : [],
        IConversionOperation Conversion => GetConversionExceptions(Conversion),
        IArrayCreationOperation Creation => Creation.DimensionSizes.Any(size => !size.ConstantValue.HasValue) ? [types.Overflow] : [],
        IArrayElementReferenceOperation => [types.IndexOutOfRange],
        IInlineArrayAccessOperation Access => GetInlineArrayExceptions(Access),
        ISimpleAssignmentOperation { Target: IArrayElementReferenceOperation { Type.IsReferenceType: true } } => [types.ArrayTypeMismatch],
        IForEachLoopOperation Loop => GetForEachExceptions(Loop),
        ISwitchExpressionOperation { IsExhaustive: false } => [types.SwitchExpression],
        _ => [],
    };

    private INamedTypeSymbol?[] GetArithmeticExceptions(BinaryOperatorKind kind, IOperation left, IOperation right, bool isChecked, IMethodSymbol? operatorMethod)
    {
        // A user-defined operator is a call, and pointer arithmetic is excluded.
        if (operatorMethod is not null || left.Type is IPointerTypeSymbol || right.Type is IPointerTypeSymbol)
            return [];

        (bool IsDivision, bool IsArithmetic) = ClassifyArithmeticOperator(kind);
        ITypeSymbol? DivisorType = GetUnderlyingType(right.Type);
        List<INamedTypeSymbol?> TypeList = [];

        if (CanDivideByZero(IsDivision, DivisorType, right))
            TypeList.Add(types.DivideByZero);

        if (CanOverflow(IsDivision, IsArithmetic, isChecked, DivisorType, left, right))
            TypeList.Add(types.Overflow);

        return [.. TypeList];
    }

    private static bool CanDivideByZero(bool isDivision, ITypeSymbol? divisorType, IOperation right)
        => isDivision && divisorType is not null && (IsIntegral(divisorType) || IsDecimal(divisorType)) && !IsConstant(right, value => value != 0);

    // Dividing the minimum value of int or long by -1 overflows, even in an unchecked context.
    private static bool CanOverflow(bool isDivision, bool isArithmetic, bool isChecked, ITypeSymbol? divisorType, IOperation left, IOperation right)
    {
        bool IsMinValueDivision = isDivision &&
                                  divisorType?.SpecialType is SpecialType.System_Int32 or SpecialType.System_Int64 &&
                                  !IsConstant(right, value => value != -1);

        return (isArithmetic && (isChecked || IsDecimal(divisorType) || IsDecimal(GetUnderlyingType(left.Type)))) || IsMinValueDivision;
    }

    // A division or a remainder is also arithmetic.
    private static (bool IsDivision, bool IsArithmetic) ClassifyArithmeticOperator(BinaryOperatorKind kind)
    {
        bool IsDivision = kind is BinaryOperatorKind.Divide or BinaryOperatorKind.Remainder;
        return (IsDivision, IsDivision || kind is BinaryOperatorKind.Add or BinaryOperatorKind.Subtract or BinaryOperatorKind.Multiply);
    }

    private INamedTypeSymbol?[] GetConversionExceptions(IConversionOperation operation)
    {
        // A user-defined conversion is a call.
        if (operation.OperatorMethod is not null || operation.IsImplicit)
            return [];

        Conversion Conversion = operation.GetConversion();
        List<INamedTypeSymbol?> TypeList = [];

        // An explicit conversion of the elements of a tuple can throw any of the exceptions below.
        if (GetTupleConversions(operation.Operand.Type, operation.Type).Any(conversion => conversion.IsExplicit))
            return [types.Overflow, types.InvalidCast, types.InvalidOperation];

        if (operation.IsChecked || (Conversion.IsNumeric && (IsDecimal(operation.Type) || IsDecimal(operation.Operand.Type))))
            TypeList.Add(types.Overflow);

        if (Conversion.IsExplicit && (Conversion.IsReference || Conversion.IsUnboxing))
            TypeList.Add(types.InvalidCast);

        if (Conversion.IsExplicit && Conversion.IsNullable && IsNullableValueType(operation.Operand.Type) && !IsNullableValueType(operation.Type))
            TypeList.Add(types.InvalidOperation);

        return [.. TypeList];
    }

    // The compiler checks a constant index. A range gets a slice of a span, which throws another exception than an index.
    private INamedTypeSymbol?[] GetInlineArrayExceptions(IInlineArrayAccessOperation operation)
    {
        if (operation.Argument.ConstantValue.HasValue)
        {
            return [];
        }
        else
        {
            // ! An inline array access binds only with an int, Index or Range argument.
            ITypeSymbol OperationArgumentType = operation.Argument.Type!;

            return OperationArgumentType.ToDisplayString() == RangeTypeName ? [types.ArgumentOutOfRange] : [types.IndexOutOfRange];
        }
    }

    private INamedTypeSymbol?[] GetForEachExceptions(IForEachLoopOperation loop)
    {
        CommonForEachStatementSyntax Statement = (CommonForEachStatementSyntax)loop.Syntax;
        Conversion ElementConversion = models.GetModel(Statement.SyntaxTree).GetForEachStatementInfo(Statement).ElementConversion;

        return ElementConversion.IsExplicit && (ElementConversion.IsReference || ElementConversion.IsUnboxing) ? [types.InvalidCast] : [];
    }

    private static INamedTypeSymbol? GetInitializedType(IOperation operation) => operation switch
    {
        IFieldReferenceOperation { Field.IsConst: true } => null,
        IMemberReferenceOperation { Member.IsStatic: true } Reference => Reference.Member.ContainingType,
        IInvocationOperation { TargetMethod.IsStatic: true } Invocation => Invocation.TargetMethod.ContainingType,
        IObjectCreationOperation Creation => Creation.Type as INamedTypeSymbol,
        _ => null,
    };

    // A type with a static field or property initializer has an implicit static constructor.
    private static bool HasTypeInitializer(INamedTypeSymbol type)
        => type.StaticConstructors.Length > 0;

    // A character has no conversion to decimal through IConvertible.
    private static bool IsConstant(IOperation operation, Func<decimal, bool> predicate)
        => operation.ConstantValue is { HasValue: true, Value: IConvertible Value } &&
           predicate(Value is char Character ? Character : Value.ToDecimal(CultureInfo.InvariantCulture));

    private static ITypeSymbol? GetUnderlyingType(ITypeSymbol? type)
        => type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } Nullable ? Nullable.TypeArguments[0] : type;

    private static bool IsNullableValueType(ITypeSymbol? type)
        => type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T };

    private static bool IsDecimal(ITypeSymbol? type)
        => GetUnderlyingType(type)?.SpecialType == SpecialType.System_Decimal;

    private static bool IsIntegral(ITypeSymbol type) => type.SpecialType is
        SpecialType.System_SByte or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16 or
        SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64 or
        SpecialType.System_Char or SpecialType.System_IntPtr or SpecialType.System_UIntPtr;
}
