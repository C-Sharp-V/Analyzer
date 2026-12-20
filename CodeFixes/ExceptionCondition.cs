namespace CSharpV.CodeFixes;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Xml;
using System.Xml.Linq;
using CSharpV.Adpt.Pattern;
using CSharpV.Analyzers;
using CSharpV.StrykerTools;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Generates the condition of a <c>&lt;precondition&gt;</c> tag from the description of the <c>&lt;exception&gt;</c> tag it replaces.
/// </summary>
internal static class ExceptionCondition
{
    /// <summary>
    /// Generates the condition of the precondition that replaces an exception tag, if its description matches a known pattern.
    /// </summary>
    /// <param name="attribute">The <c>cref</c> attribute of the exception tag.</param>
    /// <param name="model">The semantic model of the document.</param>
    /// <param name="patternList">The known patterns.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The condition, as a C# expression, or the empty string if the description matches no known pattern.</returns>
    public static string Generate(XmlCrefAttributeSyntax attribute, SemanticModel model, PatternList patternList, CancellationToken cancellationToken)
    {
        // ! The analyzer reports the diagnostic only on a top-level tag of a method, a constructor, a type, a property or an indexer, which is the first member declaration above the comment.
        MemberDeclarationSyntax Declaration = attribute.FirstAncestorOrSelf<MemberDeclarationSyntax>()!;

        // ! The analyzer reports the diagnostic only if the declaration supports contract tags.
        DocumentedMember Member = DocumentedMember.Create(Declaration, model, cancellationToken)!;

        // ! A declaration that supports contract tags always has a declared symbol, which DocumentedMember.Create already requires.
        ISymbol Symbol = model.GetDeclaredSymbol(Declaration, cancellationToken)!;

        List<DocumentationTag> TagList = [.. DocumentationTag.GetTags(Declaration).Where(item => item.LocalName == ExceptionTag.TagName)];
        int Index = TagList.FindIndex(item => item.Attributes.Contains(attribute));
        List<XElement> ElementList = ReadExceptionElements(Symbol, cancellationToken);

        // The tags of the syntax and the elements of the comment correspond in order, unless the comment is not well-formed.
        Debug.Assert(Index.IsFound);

        if (ElementList.Count != TagList.Count)
            return string.Empty;

        ImmutableArray<CodeMember> CoveredList = Member.GetCoveredMembers(TagList[Index], out _);

        if (CoveredList.IsEmpty)
            return string.Empty;

        HashSet<string> ParameterSet = GetCommonParameters(CoveredList);
        string Receiver = GetReceiver(Symbol);

        // The condition is the empty string if the description matches no pattern.
        _ = patternList.TryConvert(ElementList[Index], ParameterSet.Contains, Receiver, out _, out string Condition);
        return Condition;
    }

    /// <summary>
    /// Escapes a condition, to write it between the double quotes of an attribute.
    /// </summary>
    /// <param name="condition">The condition.</param>
    /// <returns>The escaped condition.</returns>
    public static string EscapeAttributeValue(string condition)
        => condition.Replace("&", "&amp;").Replace("<", "&lt;").Replace("\"", "&quot;");

    // The elements are read from the documentation comment as the compiler writes it in the documentation file, with crefs resolved, so that a description matches the patterns as in the core library.
    // A comment that is not well-formed XML is written by the compiler as an XML comment, which has no root element.
    private static List<XElement> ReadExceptionElements(ISymbol symbol, CancellationToken cancellationToken)
    {
        // ! The documentation comment of a symbol declared in source is never null, only empty if there is none.
        string Xml = symbol.GetDocumentationCommentXml(cancellationToken: cancellationToken)!;

        try
        {
            return [.. XElement.Parse(Xml).Elements(ExceptionTag.TagName)];
        }
        catch (XmlException)
        {
            return [];
        }
    }

    // The condition of a tag that covers several accessors must be valid in each of them, so only the parameters that they all have are parameters.
    private static HashSet<string> GetCommonParameters(ImmutableArray<CodeMember> coveredList)
    {
        HashSet<string> Result = new(coveredList[0].Symbol.Parameters.Select(parameter => parameter.Name), StringComparer.Ordinal);

        foreach (CodeMember Item in coveredList.Skip(1))
            Result.IntersectWith(Item.Symbol.Parameters.Select(parameter => parameter.Name));

        return Result;
    }

    // The receiver is the parameter of an extension block, for a member of this block.
    private static string GetReceiver(ISymbol symbol)
        => symbol.ContainingType is { IsExtension: true, ExtensionParameter: IParameterSymbol Receiver }
            ? Receiver.Name
            : string.Empty;
}
