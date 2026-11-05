namespace CSharpV.Analyzers;

using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Represents an <c>&lt;exception&gt;</c> tag whose <c>cref</c> attribute resolves to a type.
/// </summary>
/// <param name="Tag">The tag.</param>
/// <param name="Attribute">The <c>cref</c> attribute.</param>
/// <param name="Type">The type the attribute resolves to.</param>
[DebuggerDisplay("{Type.Name,nq}")]
internal sealed record ExceptionTag(DocumentationTag Tag, XmlCrefAttributeSyntax Attribute, INamedTypeSymbol Type)
{
    /// <summary>
    /// The name of the <c>&lt;exception&gt;</c> tag.
    /// </summary>
    public const string TagName = "exception";

    /// <summary>
    /// The name of the <c>cref</c> attribute.
    /// </summary>
    public const string CrefAttributeName = "cref";

    /// <summary>
    /// Gets the <c>&lt;exception&gt;</c> tags of a member whose <c>cref</c> attribute resolves to a type.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="model">The semantic model of the member.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The tags, in source order.</returns>
    public static IEnumerable<ExceptionTag> GetTags(SyntaxNode member, SemanticModel model, CancellationToken cancellationToken)
    {
        foreach (DocumentationTag Tag in DocumentationTag.GetTags(member))
        {
            if (Tag.LocalName == TagName &&
                Tag.FindAttribute(CrefAttributeName) is XmlCrefAttributeSyntax Attribute &&
                model.GetSymbolInfo(Attribute.Cref, cancellationToken).Symbol is INamedTypeSymbol Type)
            {
                yield return new ExceptionTag(Tag, Attribute, Type);
            }
        }
    }
}
