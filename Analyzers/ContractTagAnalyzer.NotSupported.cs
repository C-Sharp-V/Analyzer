namespace CSharpV.Analyzers;

using System.Diagnostics;
using CSharpV.StrykerTools;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <content>
/// Reports contract tags on members other than methods, instance constructors, properties and indexers, and on the members of unions (CSV2000).
/// </content>
public sealed partial class ContractTagAnalyzer
{
    private static void ReportNotSupported(SemanticModelAnalysisContext context, MemberDeclarationSyntax member, ContractTag tag)
    {
        GetKindAndName(context.SemanticModel, member, out LocalizableString Kind, out string Name);
        context.ReportDiagnostic(Diagnostic.Create(Descriptors.ContractTagNotSupported, tag.Name.GetLocation(), tag.Name.LocalName.ValueText, Kind, Name));
    }

    // A method, for example, is supported in other types, so the message names it as a member of a union.
    private static void ReportNotSupportedInUnion(SemanticModelAnalysisContext context, MemberDeclarationSyntax member, ContractTag tag)
    {
        GetKindAndName(context.SemanticModel, member, out _, out string Name);
        context.ReportDiagnostic(Diagnostic.Create(Descriptors.ContractTagNotSupported, tag.Name.GetLocation(), tag.Name.LocalName.ValueText, MemberKind(nameof(Resources.MemberKindUnionMember)), Name));
    }

    private static void GetKindAndName(SemanticModel model, MemberDeclarationSyntax member, out LocalizableString kind, out string name)
    {
        kind = MemberKind(nameof(Resources.MemberKindMember));
        name = model.GetDeclaredSymbol(member)?.Name ?? string.None;

        if (member is RecordDeclarationSyntax Record)
            (kind, name) = (MemberKind(Record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) ? nameof(Resources.MemberKindRecordStruct) : nameof(Resources.MemberKindRecord)), Record.Identifier.ValueText);
        else if (member is ClassDeclarationSyntax Class)
            (kind, name) = (MemberKind(nameof(Resources.MemberKindClass)), Class.Identifier.ValueText);
        else if (member is StructDeclarationSyntax Struct)
            (kind, name) = (MemberKind(nameof(Resources.MemberKindStruct)), Struct.Identifier.ValueText);
        else if (member is InterfaceDeclarationSyntax Interface)
            (kind, name) = (MemberKind(nameof(Resources.MemberKindInterface)), Interface.Identifier.ValueText);
        else if (member is EnumDeclarationSyntax Enum)
            (kind, name) = (MemberKind(nameof(Resources.MemberKindEnum)), Enum.Identifier.ValueText);
        else
            GetOtherKindAndName(member, ref kind, ref name);
    }

    private static void GetOtherKindAndName(MemberDeclarationSyntax member, ref LocalizableString kind, ref string name)
    {
        if (member is DelegateDeclarationSyntax Delegate)
            (kind, name) = (MemberKind(nameof(Resources.MemberKindDelegate)), Delegate.Identifier.ValueText);
        else if (member is ExtensionBlockDeclarationSyntax Extension)
            (kind, name) = (MemberKind(nameof(Resources.MemberKindExtensionBlock)), GetReceiverTypeName(Extension));
        else if (UnionHelper.IsUnion(member))
            kind = MemberKind(nameof(Resources.MemberKindUnion));
        else
            GetMemberKindAndName(member, ref kind, ref name);
    }

    private static void GetMemberKindAndName(MemberDeclarationSyntax member, ref LocalizableString kind, ref string name)
    {
        if (member is MethodDeclarationSyntax Method)
            (kind, name) = (MemberKind(nameof(Resources.MemberKindMethod)), Method.Identifier.ValueText);
        else if (member is ConstructorDeclarationSyntax Constructor)
            (kind, name) = (MemberKind(Constructor.Modifiers.Any(SyntaxKind.StaticKeyword) ? nameof(Resources.MemberKindStaticConstructor) : nameof(Resources.MemberKindConstructor)), Constructor.Identifier.ValueText);
        else if (member is DestructorDeclarationSyntax Destructor)
            (kind, name) = (MemberKind(nameof(Resources.MemberKindFinalizer)), Destructor.Identifier.ValueText);
        else if (member is OperatorDeclarationSyntax Operator)
            (kind, name) = (MemberKind(nameof(Resources.MemberKindOperator)), Operator.OperatorToken.ValueText);
        else if (member is ConversionOperatorDeclarationSyntax Conversion)
            (kind, name) = (MemberKind(nameof(Resources.MemberKindConversionOperator)), Conversion.Type.ToString());
        else
            GetDataMemberKindAndName(member, ref kind, ref name);
    }

    // A member that is none of these keeps the kind and the name it is given.
    private static void GetDataMemberKindAndName(MemberDeclarationSyntax member, ref LocalizableString kind, ref string name)
    {
        if (member is PropertyDeclarationSyntax Property)
            (kind, name) = (MemberKind(nameof(Resources.MemberKindProperty)), Property.Identifier.ValueText);
        else if (member is IndexerDeclarationSyntax Indexer)
            (kind, name) = (MemberKind(nameof(Resources.MemberKindIndexer)), Indexer.ThisKeyword.ValueText);
        else if (member is EventDeclarationSyntax Event)
            (kind, name) = (MemberKind(nameof(Resources.MemberKindEvent)), Event.Identifier.ValueText);
        else if (member is EventFieldDeclarationSyntax EventField)
            (kind, name) = (MemberKind(nameof(Resources.MemberKindEvent)), GetFirstVariableName(EventField.Declaration));
        else if (member is FieldDeclarationSyntax Field)
            (kind, name) = (MemberKind(nameof(Resources.MemberKindField)), GetFirstVariableName(Field.Declaration));
        else if (member is EnumMemberDeclarationSyntax EnumMember)
            (kind, name) = (MemberKind(nameof(Resources.MemberKindEnumMember)), EnumMember.Identifier.ValueText);
    }

    private static LocalizableResourceString MemberKind(string resourceName)
        => LocalizedText.Create(resourceName);

    private static string GetFirstVariableName(VariableDeclarationSyntax declaration)
    {
        Debug.Assert(declaration.Variables.Count > 0, "The analyzer never sees an empty variable list");

        return declaration.Variables[0].Identifier.ValueText;
    }

    // An extension block has no name, and is identified by the type of its receiver, which a receiver has even without a parameter name. An invalid __arglist receiver (CS1669) has no type.
    private static string GetReceiverTypeName(ExtensionBlockDeclarationSyntax extension)
    {
        // ! ParameterList is never null for an extension block.
        ParameterListSyntax ParameterList = extension.ParameterList!;

        SeparatedSyntaxList<ParameterSyntax> List = ParameterList.Parameters;

        Debug.Assert(List.Count > 0, "An extension block always have at least one parameter");
        return List[0].Type?.ToString() ?? string.Empty;
    }
}
