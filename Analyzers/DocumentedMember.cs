namespace CSharpV.Analyzers;

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Represents a declaration whose documentation comment supports contract tags, and the code members whose contract these tags state.
/// </summary>
/// <param name="Declaration">The declaration of a method, an instance constructor, a type with a primary constructor, a property or an indexer.</param>
/// <param name="Members">The code members of the declaration, with the <c>get</c> accessor before the <c>set</c> or <c>init</c> accessor.</param>
/// <param name="IsPropertyOrIndexer">Whether the declaration is a property or an indexer.</param>
/// <param name="Kind">The kind of the declaration, as it begins a diagnostic message in the language of the message, such as <c>Property</c>.</param>
/// <param name="Name">The name of the declaration, as it appears in diagnostic messages.</param>
[DebuggerDisplay("{Name,nq}")]
internal sealed record DocumentedMember(SyntaxNode Declaration, ImmutableArray<CodeMember> Members, bool IsPropertyOrIndexer, LocalizableString Kind, string Name)
{
    /// <summary>
    /// The name of the <c>accessor</c> attribute.
    /// </summary>
    public const string AccessorAttributeName = "accessor";

    /// <summary>
    /// The value of the <c>accessor</c> attribute that selects the <c>get</c> accessor.
    /// </summary>
    public const string GetAccessorValue = "get";

    /// <summary>
    /// The value of the <c>accessor</c> attribute that selects the <c>set</c> or <c>init</c> accessor.
    /// </summary>
    public const string SetAccessorValue = "set";

    /// <summary>
    /// Gets the documented member of a declaration.
    /// </summary>
    /// <param name="declaration">The declaration.</param>
    /// <param name="model">The semantic model of the declaration.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The documented member, or <see langword="null"/> if the declaration does not support contract tags, such as a static constructor or a type without a primary constructor.</returns>
    public static DocumentedMember? Create(SyntaxNode declaration, SemanticModel model, CancellationToken cancellationToken) => declaration switch
    {
        MethodDeclarationSyntax Method => CreateForMethod(Method, CodeMemberKind.Method, Method.Identifier.ValueText, model, cancellationToken),
        ConstructorDeclarationSyntax Constructor => CreateForMethod(Constructor, CodeMemberKind.Constructor, Constructor.Identifier.ValueText, model, cancellationToken),
        TypeDeclarationSyntax Type => CreateForType(Type, model, cancellationToken),
        BasePropertyDeclarationSyntax Property => CreateForProperty(Property, model, cancellationToken),
        _ => null,
    };

    /// <summary>
    /// Gets the primary constructor of a type.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The primary constructor, or <see langword="null"/> if the type has none.</returns>
    public static IMethodSymbol? GetPrimaryConstructor(INamedTypeSymbol type, CancellationToken cancellationToken)
        => type.InstanceConstructors.FirstOrDefault(constructor => constructor.DeclaringSyntaxReferences.Any(reference => reference.GetSyntax(cancellationToken) is TypeDeclarationSyntax { ParameterList: not null }));

    /// <summary>
    /// Gets the code members that a tag covers, according to its <c>accessor</c> attribute.
    /// </summary>
    /// <param name="tag">The tag.</param>
    /// <param name="problem">Upon return, the problem of the <c>accessor</c> attribute, if any.</param>
    /// <returns>The code members covered by the tag, empty if the attribute selects no accessor of a property or an indexer.</returns>
    public ImmutableArray<CodeMember> GetCoveredMembers(DocumentationTag tag, out AccessorProblem problem)
    {
        problem = AccessorProblem.None;

        if (tag.FindAttribute(AccessorAttributeName) is not XmlTextAttributeSyntax Attribute)
            return Members;

        // On another member, the attribute is ignored and the tag applies as if it had none.
        if (!IsPropertyOrIndexer)
        {
            problem = AccessorProblem.NotPropertyOrIndexer;
            return Members;
        }

        string Value = ContractTag.GetValue(Attribute);
        return GetCoveredMembers(Value, out problem);
    }

    private ImmutableArray<CodeMember> GetCoveredMembers(string value, out AccessorProblem problem)
    {
        CodeMember? Selected = null;
        problem = AccessorProblem.InvalidValue;

        if (value == GetAccessorValue)
        {
            Selected = Members.FirstOrDefault(member => member.Kind == CodeMemberKind.Getter);
            problem = Selected is null ? AccessorProblem.MissingGetter : AccessorProblem.None;
        }
        else if (value == SetAccessorValue)
        {
            Selected = Members.FirstOrDefault(member => member.Kind is CodeMemberKind.Setter or CodeMemberKind.InitAccessor);
            problem = Selected is null ? AccessorProblem.MissingSetter : AccessorProblem.None;
        }

        return Selected is null ? [] : [Selected];
    }

    /// <summary>
    /// Gets the code members that the tags with a name cover, according to their <c>accessor</c> attribute.
    /// </summary>
    /// <param name="tagList">The tags of the documentation comment.</param>
    /// <param name="localName">The name of the tags to consider.</param>
    /// <returns>The code members covered by at least one of the tags, possibly more than once.</returns>
    public ImmutableArray<CodeMember> GetCoveredMembers(IEnumerable<DocumentationTag> tagList, string localName)
        => [.. tagList.Where(tag => tag.LocalName == localName).SelectMany(tag => GetCoveredMembers(tag, out _))];

    /// <summary>
    /// Checks whether a code member is declared not to throw: covered by a <c>&lt;nothrow&gt;</c> tag and by no <c>&lt;exception&gt;</c> tag.
    /// </summary>
    /// <param name="tagList">The tags of the documentation comment.</param>
    /// <param name="member">The code member.</param>
    /// <returns><see langword="true"/> if the code member is declared not to throw; otherwise, <see langword="false"/>.</returns>
    public bool IsDeclaredNoThrow(IEnumerable<DocumentationTag> tagList, CodeMember member)
        => GetCoveredMembers(tagList, ContractTag.NoThrowName).Contains(member) &&
           !GetCoveredMembers(tagList, ExceptionTag.TagName).Contains(member);

    private static DocumentedMember? CreateForMethod(BaseMethodDeclarationSyntax declaration, CodeMemberKind kind, string name, SemanticModel model, CancellationToken cancellationToken)
    {
        // ! The declared symbol of a method or constructor declaration is never null, even outside a type.
        IMethodSymbol Symbol = model.GetDeclaredSymbol(declaration, cancellationToken)!;

        if (Symbol.MethodKind == MethodKind.StaticConstructor)
            return null;

        CodeMember Member = new(kind, Symbol, name, declaration);

        return new DocumentedMember(declaration, [Member], IsPropertyOrIndexer: false, Member.CapitalizedKind, name);
    }

    // The documentation comment of a type with a primary constructor documents that constructor.
    private static DocumentedMember? CreateForType(TypeDeclarationSyntax declaration, SemanticModel model, CancellationToken cancellationToken)
    {
        // ! The declared symbol of a type declaration is never null, even in an invalid place.
        INamedTypeSymbol Type = model.GetDeclaredSymbol(declaration, cancellationToken)!;

        if (GetPrimaryConstructor(Type, cancellationToken) is not IMethodSymbol Constructor)
            return null;

        CodeMember Member = new(CodeMemberKind.Constructor, Constructor, Type.Name, declaration);

        return new DocumentedMember(declaration, [Member], IsPropertyOrIndexer: false, Member.CapitalizedKind, Type.Name);
    }

    private static DocumentedMember? CreateForProperty(BasePropertyDeclarationSyntax declaration, SemanticModel model, CancellationToken cancellationToken)
    {
        // A property outside a type is invalid, and has no type where the conditions of its accessors could be bound.
        if (declaration is not (PropertyDeclarationSyntax or IndexerDeclarationSyntax) ||
            declaration.Parent is not TypeDeclarationSyntax ||
            model.GetDeclaredSymbol(declaration, cancellationToken) is not IPropertySymbol Property)
        {
            return null;
        }

        bool IsIndexer = declaration is IndexerDeclarationSyntax;
        string PropertyName = declaration is PropertyDeclarationSyntax PropertyDeclaration ? PropertyDeclaration.Identifier.ValueText : GetIndexerName(Property);
        ImmutableArray<CodeMember>.Builder MemberList = ImmutableArray.CreateBuilder<CodeMember>();

        AddPropertyGetter(Property, MemberList, declaration, IsIndexer, PropertyName);
        AddPropertySetter(Property, MemberList, declaration, IsIndexer, PropertyName);

        LocalizableString PropertyKind = LocalizedText.Create(IsIndexer ? nameof(Resources.CodeKindIndexer) : nameof(Resources.CodeKindProperty));

        return new DocumentedMember(declaration, MemberList.ToImmutable(), IsPropertyOrIndexer: true, PropertyKind, PropertyName);
    }

    private static void AddPropertyGetter(IPropertySymbol property, ImmutableArray<CodeMember>.Builder memberList, BasePropertyDeclarationSyntax declaration, bool isIndexer, string propertyName)
    {
        if (property.GetMethod is IMethodSymbol Getter)
            memberList.Add(new CodeMember(CodeMemberKind.Getter, Getter, propertyName, declaration, isIndexer));
    }

    private static void AddPropertySetter(IPropertySymbol property, ImmutableArray<CodeMember>.Builder memberList, BasePropertyDeclarationSyntax declaration, bool isIndexer, string propertyName)
    {
        if (property.SetMethod is IMethodSymbol Setter)
            memberList.Add(new CodeMember(Setter.IsInitOnly ? CodeMemberKind.InitAccessor : CodeMemberKind.Setter, Setter, propertyName, declaration, isIndexer));
    }

    // An indexer is named this, followed by the types of its parameters.
    private static string GetIndexerName(IPropertySymbol indexer)
        => $"{SyntaxFacts.GetText(SyntaxKind.ThisKeyword)}[{string.Join(", ", indexer.Parameters.Select(parameter => parameter.Type.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat)))}]";
}
