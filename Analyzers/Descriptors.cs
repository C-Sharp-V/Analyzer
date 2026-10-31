namespace CSharpV.Analyzers;

using Microsoft.CodeAnalysis;

/// <summary>
/// Provides the descriptors of the diagnostics reported by the analyzers.
/// </summary>
internal static class Descriptors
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
    /// The address of the folder that contains the help page of each diagnostic, a Markdown file named after its ID.
    /// </summary>
    public const string HelpLinkBase = "https://github.com/C-Sharp-V/Analyzer/blob/master/Doc/";

    /// <summary>
    /// The descriptor of CSV1000, an obsolete <c>&lt;exception&gt;</c> tag.
    /// </summary>
    public static readonly DiagnosticDescriptor ObsoleteExceptionTag = new(
        "CSV1000",
        "Tag <exception> is obsolete",
        "Tag 'exception' for '{0}' is obsolete, use 'precondition' instead",
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: $"{HelpLinkBase}CSV1000.md");

    /// <summary>
    /// The descriptor of CSV1001, an exception that may be thrown but is not documented.
    /// </summary>
    public static readonly DiagnosticDescriptor UndocumentedException = new(
        "CSV1001",
        "Method may throw undocumented exception",
        "{0} '{1}' may throw '{2}', which is not documented",
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: $"{HelpLinkBase}CSV1001.md");

    /// <summary>
    /// The descriptor of CSV1002, a documented exception that cannot be thrown.
    /// </summary>
    public static readonly DiagnosticDescriptor UnthrownException = new(
        "CSV1002",
        "Method is documenting an exception it cannot throw",
        "{0} '{1}' documents '{2}', which it cannot throw",
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: $"{HelpLinkBase}CSV1002.md");

    /// <summary>
    /// The descriptor of CSV2000, a contract tag on a member other than a method.
    /// </summary>
    public static readonly DiagnosticDescriptor ContractTagNotSupported = new(
        "CSV2000",
        "Contract tag not supported on this member",
        "Tag '{0}' is not supported on {1} '{2}', only on methods",
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: $"{HelpLinkBase}CSV2000.md");

    /// <summary>
    /// The descriptor of CSV2001, a malformed <c>&lt;precondition&gt;</c> tag.
    /// </summary>
    public static readonly DiagnosticDescriptor MalformedPrecondition = new(
        "CSV2001",
        "Malformed precondition",
        "Precondition {0}",
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: $"{HelpLinkBase}CSV2001.md");

    /// <summary>
    /// The descriptor of CSV2002, an exception type that could not be resolved.
    /// </summary>
    public static readonly DiagnosticDescriptor UnresolvedExceptionType = new(
        "CSV2002",
        "Exception type could not be resolved",
        "Precondition exception type '{0}' could not be resolved",
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: $"{HelpLinkBase}CSV2002.md");

    /// <summary>
    /// The descriptor of CSV2003, an invalid exception type.
    /// </summary>
    public static readonly DiagnosticDescriptor InvalidExceptionType = new(
        "CSV2003",
        "Invalid exception type",
        "Precondition exception type '{0}' {1}",
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: $"{HelpLinkBase}CSV2003.md");

    /// <summary>
    /// The descriptor of CSV2004, an invalid condition in a precondition.
    /// </summary>
    public static readonly DiagnosticDescriptor InvalidPreconditionCondition = new(
        "CSV2004",
        "Invalid condition in precondition",
        "Precondition '{0}' is not a valid condition",
        ContractsCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: $"{HelpLinkBase}CSV2004.md");

    /// <summary>
    /// The descriptor of CSV2005, a malformed <c>&lt;postcondition&gt;</c> tag.
    /// </summary>
    public static readonly DiagnosticDescriptor MalformedPostcondition = new(
        "CSV2005",
        "Malformed postcondition",
        "Postcondition {0}",
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: $"{HelpLinkBase}CSV2005.md");

    /// <summary>
    /// The descriptor of CSV2006, an invalid condition in a postcondition.
    /// </summary>
    public static readonly DiagnosticDescriptor InvalidPostconditionCondition = new(
        "CSV2006",
        "Invalid condition in postcondition",
        "Postcondition '{0}' is not a valid condition",
        ContractsCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: $"{HelpLinkBase}CSV2006.md");

    /// <summary>
    /// The descriptor of CSV2007, a description that does not end with a period.
    /// </summary>
    public static readonly DiagnosticDescriptor DescriptionWithoutPeriod = new(
        "CSV2007",
        "Description should end with a period",
        "{0} description should end with a period",
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: $"{HelpLinkBase}CSV2007.md");
}
