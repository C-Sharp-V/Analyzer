namespace CSharpV.Analyzers;

using System.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Represents the condition of an <c>&lt;invariant&gt;</c> tag, parsed and waiting to be bound.
/// </summary>
/// <param name="Type">The declaration of the type whose documentation comment has the tag.</param>
/// <param name="Attribute">The <c>condition</c> attribute.</param>
/// <param name="Text">The text of the condition.</param>
/// <param name="Expression">The condition, parsed as an expression.</param>
[DebuggerDisplay("{Text,nq}")]
internal sealed record InvariantCondition(TypeDeclarationSyntax Type, XmlTextAttributeSyntax Attribute, string Text, ExpressionSyntax Expression)
{
    /// <summary>
    /// Gets the annotation that finds the condition in the copy of the syntax tree where it is bound.
    /// </summary>
    public SyntaxAnnotation Annotation { get; } = new();
}
