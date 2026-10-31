namespace CSharpV.Analyzers;

using System.Diagnostics;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Represents a <c>&lt;precondition&gt;</c> or <c>&lt;postcondition&gt;</c> tag in a documentation comment.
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
    /// The name of the <c>condition</c> attribute.
    /// </summary>
    public const string ConditionAttributeName = "condition";

    /// <summary>
    /// The name of the <c>exception</c> attribute.
    /// </summary>
    public const string ExceptionAttributeName = "exception";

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
    /// Gets a value indicating whether the tag is a <c>&lt;precondition&gt;</c> tag.
    /// </summary>
    public bool IsPrecondition => Tag.LocalName == PreconditionName;

    /// <summary>
    /// Gets the name of the tag as it appears in a diagnostic message, in the language of the message.
    /// </summary>
    public LocalizableString DisplayName => LocalizedText.Create(IsPrecondition ? nameof(Resources.TagNamePrecondition) : nameof(Resources.TagNamePostcondition));

    /// <summary>
    /// Gets the names of the attributes that the tag requires, which are also the only ones it allows.
    /// </summary>
    public string[] RequiredAttributeNames => IsPrecondition ? [ConditionAttributeName, ExceptionAttributeName] : [ConditionAttributeName];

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
