namespace CSharpV.Analyzers;

using System.Diagnostics;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Represents a <c>&lt;precondition&gt;</c>, <c>&lt;postcondition&gt;</c>, <c>&lt;nothrow&gt;</c> or <c>&lt;invariant&gt;</c> tag in a documentation comment.
/// </summary>
/// <param name="Tag">The documentation tag.</param>
[DebuggerDisplay("{Tag.LocalName,nq}")]
internal sealed record ContractTag(DocumentationTag Tag)
{
    /// <summary>
    /// The name of the <c>&lt;precondition&gt;</c> tag.
    /// </summary>
    public const string PreconditionName = "precondition";

    /// <summary>
    /// The name of the <c>&lt;postcondition&gt;</c> tag.
    /// </summary>
    public const string PostconditionName = "postcondition";

    /// <summary>
    /// The name of the <c>&lt;nothrow&gt;</c> tag.
    /// </summary>
    public const string NoThrowName = "nothrow";

    /// <summary>
    /// The name of the <c>&lt;invariant&gt;</c> tag.
    /// </summary>
    public const string InvariantName = "invariant";

    /// <summary>
    /// The name of the <c>condition</c> attribute.
    /// </summary>
    public const string ConditionAttributeName = "condition";

    /// <summary>
    /// The name of the <c>cref</c> attribute.
    /// </summary>
    public const string CrefAttributeName = "cref";

    /// <summary>
    /// Gets the name of the tag in its start tag.
    /// </summary>
    public XmlNameSyntax Name => Tag.Name;

    /// <summary>
    /// Gets the attributes of the tag.
    /// </summary>
    public SyntaxList<XmlAttributeSyntax> Attributes => Tag.Attributes;

    /// <summary>
    /// Gets the content of the tag, empty if the tag is an empty element.
    /// </summary>
    public SyntaxList<XmlNodeSyntax> Content => Tag.Content;

    /// <summary>
    /// Gets the kind of the tag.
    /// </summary>
    public ContractTagKind Kind => Tag.LocalName switch
    {
        PreconditionName => ContractTagKind.Precondition,
        PostconditionName => ContractTagKind.Postcondition,
        InvariantName => ContractTagKind.Invariant,
        _ => ContractTagKind.NoThrow,
    };

    /// <summary>
    /// Gets the name of a <c>&lt;precondition&gt;</c>, <c>&lt;postcondition&gt;</c> or <c>&lt;invariant&gt;</c> tag as it appears in a diagnostic message, in the language of the message.
    /// </summary>
    public LocalizableString DisplayName => LocalizedText.Create(
        Kind == ContractTagKind.Precondition ? nameof(Resources.TagNamePrecondition) :
        Kind == ContractTagKind.Invariant ? nameof(Resources.TagNameInvariant) :
        nameof(Resources.TagNamePostcondition));

    /// <summary>
    /// Gets the names of the attributes that a <c>&lt;precondition&gt;</c>, <c>&lt;postcondition&gt;</c> or <c>&lt;invariant&gt;</c> tag requires, which are also the only ones it allows.
    /// </summary>
    public string[] RequiredAttributeNames => Kind == ContractTagKind.Precondition ? [ConditionAttributeName, CrefAttributeName] : [ConditionAttributeName];

    /// <summary>
    /// Checks whether the documentation comments of a member declare that it does not throw: they have a <c>&lt;nothrow&gt;</c> tag, well-formed or not, and no <c>&lt;exception&gt;</c> tag.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true"/> if the member is declared not to throw; otherwise, <see langword="false"/>.</returns>
    public static bool IsDeclaredNoThrow(SyntaxNode member)
        => DocumentationTag.HasTag(member, NoThrowName) && !DocumentationTag.HasTag(member, ExceptionTag.TagName);

    /// <summary>
    /// Finds the first attribute with a name and no prefix.
    /// </summary>
    /// <param name="name">The name of the attribute.</param>
    /// <returns>The first attribute found, or <see langword="null"/> if there is none.</returns>
    public XmlAttributeSyntax? FindAttribute(string name)
        => Tag.FindAttribute(name);

    /// <summary>
    /// Gets the value of an attribute, with entities replaced by the characters they stand for.
    /// </summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The value of the attribute.</returns>
    public static string GetValue(XmlTextAttributeSyntax attribute)
        => string.Concat(attribute.TextTokens.Select(token => token.ValueText));
}
