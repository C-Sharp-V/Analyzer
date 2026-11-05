namespace CSharpV.Analyzers;

using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Reports malformed <c>&lt;precondition&gt;</c> and <c>&lt;postcondition&gt;</c> tags (CSV2001 and CSV2005).
/// </summary>
public sealed partial class ContractTagAnalyzer
{
    private static bool IsMalformed(SemanticModelAnalysisContext context, ContractTag tag)
    {
        DiagnosticDescriptor Descriptor = tag.Kind == ContractTagKind.Precondition ? Descriptors.MalformedPrecondition : Descriptors.MalformedPostcondition;
        string[] RequiredNameList = tag.RequiredAttributeNames;

        foreach (XmlAttributeSyntax Attribute in tag.Attributes)
        {
            // The accessor attribute is allowed whatever the member and the value: CSV2011 checks them.
            if (IsAccessorAttribute(Attribute) || (Attribute.Name.Prefix is null && Array.IndexOf(RequiredNameList, Attribute.Name.LocalName.ValueText) >= 0))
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
