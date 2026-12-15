namespace CSharpV.Analyzers;

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <content>
/// Creates the synthetic methods where the conditions of primary constructors and accessors are bound.
/// </content>
public sealed partial class ContractTagAnalyzer
{
    private const string SyntheticMethodPrefix = "CSharpV_Contract";
    private const string ValueParameterName = "value";

    // A primary constructor or an accessor cannot be given a body without changing the type: an explicit constructor must chain to the primary constructor (CS8862), and an accessor with a body is no longer auto-implemented.
    private static void AddSyntheticMethod(Dictionary<SyntaxNode, List<MemberDeclarationSyntax>> syntheticTable, CodeMember member, BlockSyntax body, CancellationToken cancellationToken)
    {
        SyntaxNode Container = member.Declaration is BasePropertyDeclarationSyntax { Parent: TypeDeclarationSyntax PropertyContainer } ? PropertyContainer : member.Declaration;
        string Name = $"{SyntheticMethodPrefix}{syntheticTable.Values.Sum(list => list.Count)}";

        if (!syntheticTable.TryGetValue(Container, out List<MemberDeclarationSyntax>? SyntheticList))
        {
            SyntheticList = [];
            syntheticTable.Add(Container, SyntheticList);
        }

        SyntheticList.Add(CreateSyntheticMethod(member, body, Name, cancellationToken));
    }

    // The invariants of a type are bound in a parameterless instance method of the type that returns void, added to the declaration that has the tags.
    private static void AddInvariantMethod(Dictionary<SyntaxNode, List<MemberDeclarationSyntax>> syntheticTable, TypeDeclarationSyntax type, BlockSyntax body)
    {
        string Name = $"{SyntheticMethodPrefix}{syntheticTable.Values.Sum(list => list.Count)}";

        if (!syntheticTable.TryGetValue(type, out List<MemberDeclarationSyntax>? SyntheticList))
        {
            SyntheticList = [];
            syntheticTable.Add(type, SyntheticList);
        }

        TypeSyntax VoidType = SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.VoidKeyword));
        SyntheticList.Add(SyntaxFactory.MethodDeclaration(VoidType, SyntaxFactory.Identifier(Name)).WithBody(body).NormalizeWhitespace());
    }

    private static MethodDeclarationSyntax CreateSyntheticMethod(CodeMember member, BlockSyntax body, string name, CancellationToken cancellationToken)
    {
        TypeSyntax VoidType = SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.VoidKeyword));
        TypeSyntax ReturnType;
        ParameterListSyntax ParameterList;

        if (member.Declaration is BasePropertyDeclarationSyntax Property)
        {
            ReturnType = member.Kind == CodeMemberKind.Getter ? Property.Type.WithoutTrivia() : VoidType;
            ParameterList = GetAccessorParameters(member, Property);
        }
        else
        {
            ReturnType = VoidType;
            ParameterList = GetPrimaryConstructorParameters(member, cancellationToken);
        }

        MethodDeclarationSyntax Method = SyntaxFactory.MethodDeclaration(ReturnType, SyntaxFactory.Identifier(name)).WithParameterList(ParameterList).WithBody(body);

        if (member.Symbol.IsStatic)
            Method = Method.AddModifiers(SyntaxFactory.Token(SyntaxKind.StaticKeyword));

        // The conditions of an accessor are in the context of the property: unsafe, obsolete or experimental.
        if (member.Declaration is BasePropertyDeclarationSyntax PropertyContext)
        {
            if (PropertyContext.Modifiers.Any(SyntaxKind.UnsafeKeyword))
                Method = Method.AddModifiers(SyntaxFactory.Token(SyntaxKind.UnsafeKeyword));

            Method = Method.WithAttributeLists([.. PropertyContext.AttributeLists.Select(list => list.WithoutTrivia())]);
        }

        return Method.NormalizeWhitespace();
    }

    // The parameters of an accessor are those of its indexer, if any, and the implicit value parameter of a set or init accessor.
    private static ParameterListSyntax GetAccessorParameters(CodeMember member, BasePropertyDeclarationSyntax property)
    {
        List<ParameterSyntax> ParameterList = property is IndexerDeclarationSyntax Indexer ? [.. Indexer.ParameterList.Parameters] : [];

        if (member.Kind != CodeMemberKind.Getter)
            ParameterList.Add(SyntaxFactory.Parameter(SyntaxFactory.Identifier(ValueParameterName)).WithType(property.Type.WithoutTrivia()));

        return SyntaxFactory.ParameterList(SyntaxFactory.SeparatedList(ParameterList));
    }

    // The parameters of the synthetic method hide the parameters of the primary constructor, as the parameters of the constructor would.
    private static ParameterListSyntax GetPrimaryConstructorParameters(CodeMember member, CancellationToken cancellationToken)
    {
        ParameterListSyntax? FirstParameterList = member.Symbol.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax(cancellationToken))
                                                                                         .OfType<TypeDeclarationSyntax>()
                                                                                         .Select(declaration => declaration.ParameterList)
                                                                                         .FirstOrDefault(parameterList => parameterList is not null);

        // ! The member is a primary constructor, which is declared by the type declaration that has its parameter list.
        return FirstParameterList!.WithoutTrivia();
    }
}
