namespace CSharpV.Analyzers;

using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <content>
/// Reports malformed <c>&lt;precondition&gt;</c>, <c>&lt;postcondition&gt;</c> and <c>&lt;invariant&gt;</c> tags (CSV2001, CSV2005 and CSV2013).
/// </content>
public sealed partial class ContractTagAnalyzer
{
    private static bool IsMalformed(SemanticModelAnalysisContext context, ContractTag tag)
    {
        DiagnosticDescriptor Descriptor = tag.Kind == ContractTagKind.Precondition ? Descriptors.MalformedPrecondition :
                                          tag.Kind == ContractTagKind.Invariant ? Descriptors.MalformedInvariant :
                                          Descriptors.MalformedPostcondition;

        string[] RequiredNameList = tag.RequiredAttributeNames;

        // On a contract tag, the accessor attribute is allowed whatever the member and the value: CSV2011 checks them. An invariant applies to a type, and has no accessor.
        bool IsAccessorAllowed = tag.Kind != ContractTagKind.Invariant;

        foreach (XmlAttributeSyntax Attribute in tag.Attributes)
        {
            if ((IsAccessorAllowed && IsAccessorAttribute(Attribute)) || (Attribute.Name.Prefix is null && Array.IndexOf(RequiredNameList, Attribute.Name.LocalName.ValueText) >= 0))
                continue;

            context.ReportDiagnostic(Diagnostic.Create(Descriptor, Attribute.GetLocation(), LocalizedText.Create(nameof(Resources.MalformedUnknownAttribute), Attribute.Name.ToString())));
            return true;
        }

        foreach (string Name in RequiredNameList)
        {
            if (tag.FindAttribute(Name) is not null)
                continue;

            context.ReportDiagnostic(Diagnostic.Create(Descriptor, tag.Name.GetLocation(), LocalizedText.Create(nameof(Resources.MalformedMissingAttribute), Name)));
            return true;
        }

        return false;
    }

    private static bool IsAccessorAttribute(XmlAttributeSyntax attribute)
        => attribute.Name.Prefix is null && attribute.Name.LocalName.ValueText == DocumentedMember.AccessorAttributeName;
}
