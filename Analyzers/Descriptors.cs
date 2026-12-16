namespace CSharpV.Analyzers;

/// <summary>
/// Provides the descriptors of the diagnostics reported by the analyzers.
/// </summary>
internal static partial class Descriptors
{
    /// <summary>
    /// The category of diagnostics that check what an XML documentation comment states or how it is written.
    /// </summary>
    public const string DocumentationCategory = "Documentation";

    /// <summary>
    /// The category of diagnostics that check whether a code contract is valid.
    /// </summary>
    public const string ContractsCategory = "Contracts";

    /// <summary>
    /// The category of diagnostics that check names that can be misread.
    /// </summary>
    public const string NamingCategory = "Naming";

    /// <summary>
    /// The category of diagnostics that check how an XML documentation comment is laid out, without changing what it states.
    /// </summary>
    public const string StyleCategory = "Style";

    /// <summary>
    /// The address of the folder that contains the help page of each diagnostic, a Markdown file named after its ID.
    /// </summary>
    public const string HelpLinkBase = "https://github.com/C-Sharp-V/Analyzer/blob/master/Doc/";
}
