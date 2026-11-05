namespace CSharpV.Analyzers;

using System.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Represents the condition of a contract tag for one of the code members it covers, parsed and waiting to be bound.
/// </summary>
/// <param name="Member">The code member whose contract the tag states.</param>
/// <param name="Attribute">The <c>condition</c> attribute.</param>
/// <param name="Text">The text of the condition.</param>
/// <param name="Expression">The condition, parsed as an expression.</param>
/// <param name="IsPostcondition">Whether the tag is a <c>&lt;postcondition&gt;</c> tag.</param>
[DebuggerDisplay("{Text,nq}")]
internal sealed record ContractCondition(CodeMember Member, XmlTextAttributeSyntax Attribute, string Text, ExpressionSyntax Expression, bool IsPostcondition)
{
    /// <summary>
    /// Gets the annotation that finds the condition in the copy of the syntax tree where it is bound.
    /// </summary>
    public SyntaxAnnotation Annotation { get; } = new();
}
