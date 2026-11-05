namespace CSharpV.Analyzers;

/// <summary>
/// The problems that the <c>accessor</c> attribute of a tag can have (CSV2011).
/// </summary>
internal enum AccessorProblem
{
    /// <summary>
    /// The attribute is valid, or the tag does not have one.
    /// </summary>
    None,

    /// <summary>
    /// The tag documents something other than a property or an indexer.
    /// </summary>
    NotPropertyOrIndexer,

    /// <summary>
    /// The value of the attribute is neither <c>get</c> nor <c>set</c>.
    /// </summary>
    InvalidValue,

    /// <summary>
    /// The value is <c>get</c>, and the property or the indexer has no <c>get</c> accessor.
    /// </summary>
    MissingGetter,

    /// <summary>
    /// The value is <c>set</c>, and the property or the indexer has neither a <c>set</c> nor an <c>init</c> accessor.
    /// </summary>
    MissingSetter,
}
