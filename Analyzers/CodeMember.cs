namespace CSharpV.Analyzers;

using System.Diagnostics;
using Microsoft.CodeAnalysis;

/// <summary>
/// Represents a code member, whose contract a contract tag states: a method, an instance constructor, or an accessor of a property or an indexer.
/// </summary>
/// <param name="Kind">The kind of code member.</param>
/// <param name="Symbol">The method, the constructor or the accessor.</param>
/// <param name="Name">The name of the method, of the type for a constructor, or of the property or the indexer for an accessor, as it appears in diagnostic messages.</param>
/// <param name="Declaration">The declaration that has the documentation comment: a method, a constructor, a type with a primary constructor, a property or an indexer.</param>
/// <param name="IsOfIndexer">Whether the code member is an accessor of an indexer. Only the kind of an accessor depends on it. The default is <see langword="false"/>.</param>
[DebuggerDisplay("{Kind} {Name,nq}")]
internal sealed record CodeMember(CodeMemberKind Kind, IMethodSymbol Symbol, string Name, SyntaxNode Declaration, bool IsOfIndexer = false)
{
    /// <summary>
    /// Gets the kind of the code member, as it begins a diagnostic message in the language of the message, such as <c>Getter of property</c>.
    /// </summary>
    public LocalizableString CapitalizedKind => LocalizedText.Create(
        Kind == CodeMemberKind.Method ? nameof(Resources.CodeKindMethod) :
        Kind == CodeMemberKind.Constructor ? nameof(Resources.CodeKindConstructor) :
        Kind == CodeMemberKind.Getter ? (IsOfIndexer ? nameof(Resources.CodeKindGetterOfIndexer) : nameof(Resources.CodeKindGetterOfProperty)) :
        Kind == CodeMemberKind.Setter ? (IsOfIndexer ? nameof(Resources.CodeKindSetterOfIndexer) : nameof(Resources.CodeKindSetterOfProperty)) :
        IsOfIndexer ? nameof(Resources.CodeKindInitAccessorOfIndexer) :
        nameof(Resources.CodeKindInitAccessorOfProperty));

    /// <summary>
    /// Gets the kind of the code member, as it appears within a diagnostic message in the language of the message, such as <c>getter of property</c>.
    /// </summary>
    public LocalizableString LowercaseKind => LocalizedText.Create(
        Kind == CodeMemberKind.Method ? nameof(Resources.MemberKindMethod) :
        Kind == CodeMemberKind.Constructor ? nameof(Resources.MemberKindConstructor) :
        Kind == CodeMemberKind.Getter ? (IsOfIndexer ? nameof(Resources.MemberKindGetterOfIndexer) : nameof(Resources.MemberKindGetterOfProperty)) :
        Kind == CodeMemberKind.Setter ? (IsOfIndexer ? nameof(Resources.MemberKindSetterOfIndexer) : nameof(Resources.MemberKindSetterOfProperty)) :
        IsOfIndexer ? nameof(Resources.MemberKindInitAccessorOfIndexer) :
        nameof(Resources.MemberKindInitAccessorOfProperty));

    /// <summary>
    /// Gets a value indicating whether the code member is an accessor of a property or an indexer.
    /// </summary>
    public bool IsAccessor => Kind is CodeMemberKind.Getter or CodeMemberKind.Setter or CodeMemberKind.InitAccessor;
}
