namespace CSharpV.Analyzers;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Recognizes the union declarations of C# 15, which only the build for Roslyn 5.12 can name.
/// </summary>
internal static class UnionHelper
{
    /// <summary>
    /// Checks whether a syntax node is the declaration of a union.
    /// </summary>
    /// <param name="node">The syntax node.</param>
    /// <returns><see langword="true"/> if the node is the declaration of a union; otherwise, <see langword="false"/>.</returns>
    public static bool IsUnion(SyntaxNode? node)
#if ROSLYN_5_12
        => node is UnionDeclarationSyntax;
#else
        => false;
#endif

    /// <summary>
    /// Checks whether a declaration is a member of a union, whose contract tags are not supported. A type nested in a union has its own contracts, and is not considered a member.
    /// </summary>
    /// <param name="declaration">The declaration.</param>
    /// <returns><see langword="true"/> if the declaration is a member of a union; otherwise, <see langword="false"/>.</returns>
    public static bool IsUnionMember(SyntaxNode declaration)
        => IsUnion(declaration.Parent) && declaration is not BaseTypeDeclarationSyntax;
}
