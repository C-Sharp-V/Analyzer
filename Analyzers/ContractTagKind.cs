namespace CSharpV.Analyzers;

/// <summary>
/// The kinds of contract tags.
/// </summary>
internal enum ContractTagKind
{
    /// <summary>
    /// A <c>&lt;precondition&gt;</c> tag.
    /// </summary>
    Precondition,

    /// <summary>
    /// A <c>&lt;postcondition&gt;</c> tag.
    /// </summary>
    Postcondition,

    /// <summary>
    /// A <c>&lt;nothrow&gt;</c> tag.
    /// </summary>
    NoThrow,
}
