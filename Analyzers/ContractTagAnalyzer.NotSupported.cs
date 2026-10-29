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
        GetKindAndName(context.SemanticModel, member, out string Kind, out string Name);
        context.ReportDiagnostic(Diagnostic.Create(Descriptors.ContractTagNotSupported, tag.Name.GetLocation(), tag.Name.LocalName.ValueText, Kind, Name));
    }

    private static void GetKindAndName(SemanticModel model, MemberDeclarationSyntax member, out string kind, out string name)
        => (kind, name) = member switch
        {
            ConstructorDeclarationSyntax Constructor => ("constructor", Constructor.Identifier.ValueText),
            DestructorDeclarationSyntax Destructor => ("finalizer", Destructor.Identifier.ValueText),
            OperatorDeclarationSyntax Operator => ("operator", Operator.OperatorToken.ValueText),
            ConversionOperatorDeclarationSyntax Conversion => ("conversion operator", Conversion.Type.ToString()),
            PropertyDeclarationSyntax Property => ("property", Property.Identifier.ValueText),
            IndexerDeclarationSyntax Indexer => ("indexer", Indexer.ThisKeyword.ValueText),
            EventDeclarationSyntax Event => ("event", Event.Identifier.ValueText),
            EventFieldDeclarationSyntax EventField => ("event", GetFirstVariableName(EventField.Declaration)),
            FieldDeclarationSyntax Field => ("field", GetFirstVariableName(Field.Declaration)),
            EnumMemberDeclarationSyntax EnumMember => ("enum member", EnumMember.Identifier.ValueText),
            RecordDeclarationSyntax Record => (Record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) ? "record struct" : "record", Record.Identifier.ValueText),
            ClassDeclarationSyntax Class => ("class", Class.Identifier.ValueText),
            StructDeclarationSyntax Struct => ("struct", Struct.Identifier.ValueText),
            InterfaceDeclarationSyntax Interface => ("interface", Interface.Identifier.ValueText),
            EnumDeclarationSyntax Enum => ("enum", Enum.Identifier.ValueText),
            DelegateDeclarationSyntax Delegate => ("delegate", Delegate.Identifier.ValueText),
            _ => ("member", model.GetDeclaredSymbol(member)?.Name ?? string.Empty),
        };

    private static string GetFirstVariableName(VariableDeclarationSyntax declaration)
        => declaration.Variables.Count > 0 ? declaration.Variables[0].Identifier.ValueText : string.Empty;
}
