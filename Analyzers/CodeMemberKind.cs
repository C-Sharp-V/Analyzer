namespace CSharpV.Analyzers;

/// <summary>
/// The kinds of code members, whose contract a contract tag states.
/// </summary>
internal enum CodeMemberKind
{
    /// <summary>
    /// A method.
    /// </summary>
    Method,

    /// <summary>
    /// An instance constructor, including a primary constructor.
    /// </summary>
    Constructor,

    /// <summary>
    /// The <c>get</c> accessor of a property or an indexer.
    /// </summary>
    Getter,

    /// <summary>
    /// The <c>set</c> accessor of a property or an indexer.
    /// </summary>
    Setter,

    /// <summary>
    /// The <c>init</c> accessor of a property or an indexer.
    /// </summary>
    InitAccessor,
}
