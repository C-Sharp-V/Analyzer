namespace CSharpV.Analyzers;

using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using CSharpV.StrykerTools;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Represents a top-level tag in the documentation comment of a member.
/// </summary>
/// <param name="Node">The syntax node of the tag.</param>
/// <param name="Name">The name of the tag in its start tag.</param>
/// <param name="Attributes">The attributes of the tag.</param>
/// <param name="Content">The content of the tag, empty if the tag is an empty element.</param>
[DebuggerDisplay("{Name.LocalName.ValueText,nq}")]
internal sealed record DocumentationTag(XmlNodeSyntax Node, XmlNameSyntax Name, SyntaxList<XmlAttributeSyntax> Attributes, SyntaxList<XmlNodeSyntax> Content)
{
    /// <summary>
    /// Gets the name of the tag if it has no prefix, or an empty string otherwise.
    /// </summary>
    public string LocalName => Name.Prefix is null ? Name.LocalName.ValueText : string.None;

    /// <summary>
    /// Gets the top-level tags in the documentation comments of a member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>The tags, in source order.</returns>
    public static IEnumerable<DocumentationTag> GetTags(SyntaxNode member)
        => DocumentationComment.GetComments(member).SelectMany(GetTags);

    /// <summary>
    /// Gets the top-level tags in a documentation comment.
    /// </summary>
    /// <param name="comment">The documentation comment.</param>
    /// <returns>The tags, in source order.</returns>
    public static IEnumerable<DocumentationTag> GetTags(DocumentationCommentTriviaSyntax comment)
    {
        foreach (XmlNodeSyntax Node in comment.Content)
        {
            if (Node is XmlElementSyntax Element)
                yield return new DocumentationTag(Element, Element.StartTag.Name, Element.StartTag.Attributes, Element.Content);
            else if (Node is XmlEmptyElementSyntax EmptyElement)
                yield return new DocumentationTag(EmptyElement, EmptyElement.Name, EmptyElement.Attributes, default);
        }
    }

    /// <summary>
    /// Checks whether the documentation comments of a member have a top-level tag with a name and no prefix.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="localName">The name of the tag.</param>
    /// <returns><see langword="true"/> if the member has at least one such tag, whatever its attributes and content; otherwise, <see langword="false"/>.</returns>
    public static bool HasTag(SyntaxNode member, string localName)
        => GetTags(member).Any(tag => tag.LocalName == localName);

    /// <summary>
    /// Finds the first attribute with a name and no prefix.
    /// </summary>
    /// <param name="name">The name of the attribute.</param>
    /// <returns>The first attribute found, or <see langword="null"/> if there is none.</returns>
    public XmlAttributeSyntax? FindAttribute(string name)
        => Attributes.FirstOrDefault(attribute => attribute.Name.Prefix is null && attribute.Name.LocalName.ValueText == name);
}
