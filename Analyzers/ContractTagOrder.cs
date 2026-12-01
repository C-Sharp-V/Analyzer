namespace CSharpV.Analyzers;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Represents the order of the tags that state the contract of a member in its documentation comment.
/// </summary>
internal sealed class ContractTagOrder
{
    /// <summary>
    /// The name of the option that contains the order of the groups of tags.
    /// </summary>
    public const string OptionName = "csharpv_contract_tag_order";

    #region Init
    private ContractTagOrder(ImmutableArray<ContractTagGroup> groupList)
    {
        GroupList = groupList;
    }

    /// <summary>
    /// Gets the order configured by the options of a syntax tree.
    /// </summary>
    /// <param name="options">The options of the syntax tree.</param>
    /// <returns>The configured order, or the default order if the option is missing or not valid.</returns>
    public static ContractTagOrder Create(AnalyzerConfigOptions options)
        => new(options.TryGetValue(OptionName, out string? Value) && TryParse(Value, out ImmutableArray<ContractTagGroup> GroupList) ? GroupList : DefaultGroupList);
    #endregion

    /// <summary>
    /// Gets the tags of a documentation comment that belong to a group.
    /// </summary>
    /// <param name="comment">The documentation comment.</param>
    /// <returns>The tags, in source order.</returns>
    public static List<DocumentationTag> GetOrderedTags(DocumentationCommentTriviaSyntax comment)
        => [.. DocumentationTag.GetTags(comment).Where(tag => TryGetGroup(tag, out _))];

    /// <summary>
    /// Gets the position of a tag that belongs to a group.
    /// </summary>
    /// <param name="tag">The tag.</param>
    /// <returns>The position of the group of the tag in the order.</returns>
    public int GetPosition(DocumentationTag tag)
    {
        _ = TryGetGroup(tag, out ContractTagGroup Group);
        return GroupList.IndexOf(Group);
    }

    private static bool TryGetGroup(DocumentationTag tag, out ContractTagGroup group)
    {
        (bool HasGroup, group) = tag.LocalName switch
        {
            ContractTag.PreconditionName => (true, ContractTagGroup.Precondition),
            ExceptionTag.TagName or ContractTag.NoThrowName => (true, ContractTagGroup.Exception),
            ContractTag.PostconditionName => (true, ContractTagGroup.Postcondition),
            _ => (false, default),
        };

        return HasGroup;
    }

    private static bool TryParse(string value, out ImmutableArray<ContractTagGroup> groupList)
    {
        string[] NameList = value.Split(',');
        groupList = [.. DefaultGroupList.OrderBy(group => Array.FindIndex(NameList, name => IsName(name, group)))];

        return NameList.Length == DefaultGroupList.Length &&
               DefaultGroupList.All(group => NameList.Any(name => IsName(name, group)));
    }

    private static bool IsName(string name, ContractTagGroup group)
        => string.Equals(name.Trim(), group.ToString(), StringComparison.OrdinalIgnoreCase);

    private static readonly ImmutableArray<ContractTagGroup> DefaultGroupList = [ContractTagGroup.Precondition, ContractTagGroup.Exception, ContractTagGroup.Postcondition];
    private readonly ImmutableArray<ContractTagGroup> GroupList;
}
