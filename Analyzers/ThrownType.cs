namespace CSharpV.Analyzers;

using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

/// <summary>
/// Finds the type of the exception that a <c>throw</c> statement or expression throws.
/// </summary>
internal static class ThrownType
{
    /// <summary>
    /// Gets the type of the exception that a <c>throw</c> statement or expression throws.
    /// </summary>
    /// <param name="throwOperation">The <c>throw</c> operation.</param>
    /// <param name="models">The provider of semantic models.</param>
    /// <param name="exceptionType">The <see cref="System.Exception"/> type.</param>
    /// <returns>The static type of the thrown expression, the effective base class of a type parameter, the type of the exception that a <c>throw;</c> statement rethrows, or <see langword="null"/> if the expression has no type.</returns>
    public static ITypeSymbol? Get(IThrowOperation throwOperation, SemanticModelProvider models, ITypeSymbol exceptionType)
    {
        if (throwOperation.Exception is null)
            return GetCaughtType(throwOperation.Syntax, models, exceptionType);

        IOperation Thrown = throwOperation.Exception;

        while (Thrown is IConversionOperation { IsImplicit: true } Conversion)
            Thrown = Conversion.Operand;

        return Thrown.Type is ITypeSymbol Type ? TypeHelper.GetEffectiveClass(Type, exceptionType) : null;
    }

    // A throw; statement rethrows the exception of the enclosing catch clause, whose type is the declared type, or Exception.
    private static ITypeSymbol GetCaughtType(SyntaxNode node, SemanticModelProvider models, ITypeSymbol exceptionType)
    {
        CatchClauseSyntax? Catch = node.Ancestors().TakeWhile(ancestor => !ExceptionEscape.IsFunctionBoundary(ancestor)).OfType<CatchClauseSyntax>().FirstOrDefault();

        return Catch?.Declaration is CatchDeclarationSyntax Declaration && models.GetModel(node.SyntaxTree).GetTypeInfo(Declaration.Type).Type is ITypeSymbol CaughtType
            ? CaughtType
            : exceptionType;
    }
}
