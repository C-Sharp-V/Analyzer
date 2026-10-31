namespace CSharpV.Analyzers;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Reports contract tags on members other than methods (CSV2000).
/// </summary>
public sealed partial class ContractTagAnalyzer
{
    private static void ReportNotSupported(SemanticModelAnalysisContext context, MemberDeclarationSyntax member, ContractTag tag)
    {
        GetKindAndName(context.SemanticModel, member, out LocalizableString Kind, out string Name);
        context.ReportDiagnostic(Diagnostic.Create(Descriptors.ContractTagNotSupported, tag.Name.GetLocation(), tag.Name.LocalName.ValueText, Kind, Name));
    }

    private static void GetKindAndName(SemanticModel model, MemberDeclarationSyntax member, out LocalizableString kind, out string name)
        => (kind, name) = member switch
        {
            ConstructorDeclarationSyntax Constructor => (MemberKind(nameof(Resources.MemberKindConstructor)), Constructor.Identifier.ValueText),
            DestructorDeclarationSyntax Destructor => (MemberKind(nameof(Resources.MemberKindFinalizer)), Destructor.Identifier.ValueText),
            OperatorDeclarationSyntax Operator => (MemberKind(nameof(Resources.MemberKindOperator)), Operator.OperatorToken.ValueText),
            ConversionOperatorDeclarationSyntax Conversion => (MemberKind(nameof(Resources.MemberKindConversionOperator)), Conversion.Type.ToString()),
            PropertyDeclarationSyntax Property => (MemberKind(nameof(Resources.MemberKindProperty)), Property.Identifier.ValueText),
            IndexerDeclarationSyntax Indexer => (MemberKind(nameof(Resources.MemberKindIndexer)), Indexer.ThisKeyword.ValueText),
            EventDeclarationSyntax Event => (MemberKind(nameof(Resources.MemberKindEvent)), Event.Identifier.ValueText),
            EventFieldDeclarationSyntax EventField => (MemberKind(nameof(Resources.MemberKindEvent)), GetFirstVariableName(EventField.Declaration)),
            FieldDeclarationSyntax Field => (MemberKind(nameof(Resources.MemberKindField)), GetFirstVariableName(Field.Declaration)),
            EnumMemberDeclarationSyntax EnumMember => (MemberKind(nameof(Resources.MemberKindEnumMember)), EnumMember.Identifier.ValueText),
            RecordDeclarationSyntax Record => (MemberKind(Record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) ? nameof(Resources.MemberKindRecordStruct) : nameof(Resources.MemberKindRecord)), Record.Identifier.ValueText),
            ClassDeclarationSyntax Class => (MemberKind(nameof(Resources.MemberKindClass)), Class.Identifier.ValueText),
            StructDeclarationSyntax Struct => (MemberKind(nameof(Resources.MemberKindStruct)), Struct.Identifier.ValueText),
            InterfaceDeclarationSyntax Interface => (MemberKind(nameof(Resources.MemberKindInterface)), Interface.Identifier.ValueText),
            EnumDeclarationSyntax Enum => (MemberKind(nameof(Resources.MemberKindEnum)), Enum.Identifier.ValueText),
            DelegateDeclarationSyntax Delegate => (MemberKind(nameof(Resources.MemberKindDelegate)), Delegate.Identifier.ValueText),
            ExtensionBlockDeclarationSyntax Extension => (MemberKind(nameof(Resources.MemberKindExtensionBlock)), GetReceiverTypeName(Extension)),
            _ => (MemberKind(nameof(Resources.MemberKindMember)), model.GetDeclaredSymbol(member)?.Name ?? string.Empty),
        };

    private static LocalizableResourceString MemberKind(string resourceName)
        => LocalizedText.Create(resourceName);

    private static string GetFirstVariableName(VariableDeclarationSyntax declaration)
        => declaration.Variables.Count > 0 ? declaration.Variables[0].Identifier.ValueText : string.Empty;

    // An extension block has no name, and is identified by the type of its receiver, which a receiver always has even without a parameter name.
    private static string GetReceiverTypeName(ExtensionBlockDeclarationSyntax extension)
        => extension.ParameterList is { Parameters.Count: > 0 } List ? List.Parameters[0].Type?.ToString() ?? string.Empty : string.Empty;
}
