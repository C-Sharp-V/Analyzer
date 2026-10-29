namespace CSharpV.Analyzers;

using System.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Represents the condition of a contract tag, parsed and waiting to be bound.
/// </summary>
/// <param name="Method">The method documented by the tag.</param>
/// <param name="Attribute">The <c>condition</c> attribute.</param>
/// <param name="Text">The text of the condition.</param>
/// <param name="Expression">The condition, parsed as an expression.</param>
/// <param name="IsPostcondition">Whether the tag is a <c>&lt;postcondition&gt;</c> tag.</param>
[DebuggerDisplay("{Text,nq}")]
internal sealed record ContractCondition(MethodDeclarationSyntax Method, XmlTextAttributeSyntax Attribute, string Text, ExpressionSyntax Expression, bool IsPostcondition)
{
    /// <summary>
    /// Gets the annotation that finds the condition in the copy of the syntax tree where it is bound.
    /// </summary>
    public SyntaxAnnotation Annotation { get; } = new();
}
