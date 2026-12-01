namespace CSharpV.Analyzers;

/// <summary>
/// Represents the groups of tags that state the contract of a member, by which the tags are ordered.
/// </summary>
internal enum ContractTagGroup
{
    /// <summary>
    /// The <c>&lt;precondition&gt;</c> tags.
    /// </summary>
    Precondition,

    /// <summary>
    /// The <c>&lt;exception&gt;</c> and <c>&lt;nothrow&gt;</c> tags.
    /// </summary>
    Exception,

    /// <summary>
    /// The <c>&lt;postcondition&gt;</c> tags.
    /// </summary>
    Postcondition,
}
