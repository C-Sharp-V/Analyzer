namespace CSharpV.Analyzers;

using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

/// <content>
/// Finds the calls that an operation makes without exposing them, such as the formatting of the operands of a string concatenation.
/// </content>
internal sealed partial class ThrowSearch
{
    private static IEnumerable<IMethodSymbol?> GetBinaryMethods(BinaryOperatorKind kind, IOperation left, IOperation right, IMethodSymbol? operatorMethod)
    {
        if (operatorMethod is not null)
            return [operatorMethod];

        bool IsConcatenation = kind == BinaryOperatorKind.Add && (IsString(left) || IsString(right));
        bool IsFormatting = IsConcatenation && !(IsFormattedWithoutCall(left) && IsFormattedWithoutCall(right));

        return IsFormatting || IsDynamic(left) || IsDynamic(right) ? [null] : [];
    }

    // The conversions to and from the type of a predefined operator are not exposed.
    private static IEnumerable<IMethodSymbol?> GetIncrementMethods(IIncrementOrDecrementOperation operation)
        => operation.OperatorMethod is not null ? [operation.OperatorMethod] :
           IsSimpleType(GetUnderlyingType(operation.Target.Type)) || operation.Target.Type is IPointerTypeSymbol ? [] :
           [null];

    private IEnumerable<IMethodSymbol?> GetConversionMethods(IConversionOperation operation)
        => operation.OperatorMethod is not null ? [operation.OperatorMethod] :
           operation.GetConversion().IsDynamic ? [null] :
           GetTupleConversions(operation.Operand.Type, operation.Type).Select(conversion => conversion.MethodSymbol).Where(method => method is not null);

    // The conversions of the elements of a tuple are not exposed.
    private IEnumerable<Conversion> GetTupleConversions(ITypeSymbol? source, ITypeSymbol? destination)
        => GetUnderlyingType(source) is INamedTypeSymbol { IsTupleType: true } Source && GetUnderlyingType(destination) is INamedTypeSymbol { IsTupleType: true } Destination
            ? Source.TupleElements.Zip(Destination.TupleElements, (first, second) => GetElementConversions(first.Type, second.Type)).SelectMany(conversions => conversions)
            : [];

    private IEnumerable<Conversion> GetElementConversions(ITypeSymbol source, ITypeSymbol destination)
        => [models.Compilation.ClassifyConversion(source, destination), .. GetTupleConversions(source, destination)];

    // Pinning an object that is not an array or a string calls its GetPinnableReference method.
    private IEnumerable<IMethodSymbol?> GetFixedMethods(FixedStatementSyntax statement)
    {
        SemanticModel Model = models.GetModel(statement.SyntaxTree);
        IEnumerable<ITypeSymbol?> TypeList = statement.Declaration.Variables.Select(variable => variable.Initializer)
                                                                            .OfType<EqualsValueClauseSyntax>()
                                                                            .Select(initializer => Model.GetTypeInfo(initializer.Value, cancellationToken).Type);

        return TypeList.All(type => type is IArrayTypeSymbol or IPointerTypeSymbol or { SpecialType: SpecialType.System_String }) ? [] : [null];
    }

    // Formatting a value calls its ToString method, or another one such as TryFormat, which is not known. An operand is often converted to object first.
    private static bool IsFormattedWithoutCall(IOperation operation)
        => operation.ConstantValue.HasValue ||
           IsSimpleType(GetUnderlyingType(operation.Type)) ||
           (operation is IConversionOperation { OperatorMethod: null } Conversion && IsFormattedWithoutCall(Conversion.Operand));

    private static bool IsString(IOperation operation)
        => operation.Type?.SpecialType == SpecialType.System_String;

    private static bool IsDynamic(IOperation operation)
        => operation.Type?.TypeKind == TypeKind.Dynamic;

    // The members of these types that the compiler calls implicitly, to compare or to format a value, throw nothing.
    private static bool IsSimpleType(ITypeSymbol? type)
        => type is not null &&
            (type.TypeKind == TypeKind.Enum ||
             IsIntegral(type) ||
             IsDecimal(type) ||
             type.SpecialType is SpecialType.System_Boolean or SpecialType.System_Single or SpecialType.System_Double or SpecialType.System_String);
}
