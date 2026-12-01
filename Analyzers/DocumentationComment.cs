namespace CSharpV.Analyzers;

using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Finds documentation comments.
/// </summary>
internal static class DocumentationComment
{
    /// <summary>
    /// Gets the members and types that can have a documentation comment.
    /// </summary>
    /// <param name="root">The root of the syntax tree.</param>
    /// <returns>The members and types, in source order.</returns>
    public static IEnumerable<MemberDeclarationSyntax> GetDocumentableMembers(SyntaxNode root)
    {
        foreach (SyntaxNode Node in root.DescendantNodes(node => node is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax or TypeDeclarationSyntax or EnumDeclarationSyntax))
            if (Node is MemberDeclarationSyntax Member and not (BaseNamespaceDeclarationSyntax or GlobalStatementSyntax or IncompleteMemberSyntax))
                yield return Member;
    }

    /// <summary>
    /// Gets the documentation comments of a member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>The documentation comments, in source order.</returns>
    public static IEnumerable<DocumentationCommentTriviaSyntax> GetComments(SyntaxNode member)
        => member.GetLeadingTrivia().Select(trivia => trivia.GetStructure()).OfType<DocumentationCommentTriviaSyntax>();
}
