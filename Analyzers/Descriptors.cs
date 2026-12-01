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

    /// <summary>
    /// The descriptor of CSV1000, an obsolete <c>&lt;exception&gt;</c> tag.
    /// </summary>
    public static readonly DiagnosticDescriptor ObsoleteExceptionTag = new(
        "CSV1000",
        LocalizedText.Create(nameof(Resources.CSV1000Title)),
        LocalizedText.Create(nameof(Resources.CSV1000Message)),
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "An <exception> tag of a method, a constructor, a property or an indexer documents ArgumentException or a type that derives from it. A requirement on the arguments is better stated by a <precondition> tag, whose condition a client can check before the call.",
        helpLinkUri: $"{HelpLinkBase}CSV1000.md");

    /// <summary>
    /// The descriptor of CSV1001, an exception that may be thrown but is not documented.
    /// </summary>
    public static readonly DiagnosticDescriptor UndocumentedException = new(
        "CSV1001",
        LocalizedText.Create(nameof(Resources.CSV1001Title)),
        LocalizedText.Create(nameof(Resources.CSV1001Message)),
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A documented method or constructor contains a throw statement or expression for an exception that can escape it, and that is not documented by an <exception> tag for its type or one of its base types.",
        helpLinkUri: $"{HelpLinkBase}CSV1001.md");

    /// <summary>
    /// The descriptor of CSV1002, a documented exception that cannot be thrown.
    /// </summary>
    public static readonly DiagnosticDescriptor UnthrownException = new(
        "CSV1002",
        LocalizedText.Create(nameof(Resources.CSV1002Title)),
        LocalizedText.Create(nameof(Resources.CSV1002Message)),
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A method or constructor documents an exception with an <exception> tag, but neither its code nor the members it calls can throw that exception, one of its base types or one of its descendants, and let it escape.",
        helpLinkUri: $"{HelpLinkBase}CSV1002.md");

    /// <summary>
    /// The descriptor of CSV1003, a local variable called <c>result</c> that the method does not return.
    /// </summary>
    public static readonly DiagnosticDescriptor ResultLocalNotReturned = new(
        "CSV1003",
        LocalizedText.Create(nameof(Resources.CSV1003Title)),
        LocalizedText.Create(nameof(Resources.CSV1003Message)),
        NamingCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A method declares a local variable called result in a top-level statement of its body, but a return statement returns another expression. In a postcondition, result is the return value of the method, and a reader can mistake this local for it.",
        helpLinkUri: $"{HelpLinkBase}CSV1003.md");

    /// <summary>
    /// The descriptor of CSV1004, a project built with the C#V compiler that does not generate its documentation file.
    /// </summary>
    public static readonly DiagnosticDescriptor DocumentationFileRequired = new(
        "CSV1004",
        LocalizedText.Create(nameof(Resources.CSV1004Title)),
        LocalizedText.Create(nameof(Resources.CSV1004Message)),
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The project is built with the C#V compiler, but documentation comments are not parsed as XML, since GenerateDocumentationFile is not set to true. The C#V compiler then checks no condition, and the analyzer reports none of its diagnostics that examine documentation comments.",
        helpLinkUri: $"{HelpLinkBase}CSV1004.md",
        customTags: [WellKnownDiagnosticTags.CompilationEnd]);

    /// <summary>
    /// The descriptor of CSV1005, an exception that a method declared not to throw may throw.
    /// </summary>
    public static readonly DiagnosticDescriptor NoThrowViolation = new(
        "CSV1005",
        LocalizedText.Create(nameof(Resources.CSV1005Title)),
        LocalizedText.Create(nameof(Resources.CSV1005Message)),
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A method, a constructor or an accessor covered by a <nothrow> tag and by no <exception> tag contains a throw statement or expression for an exception that can escape it. The exceptions of preconditions, ArgumentException and its derived types, are not reported.",
        helpLinkUri: $"{HelpLinkBase}CSV1005.md");

    /// <summary>
    /// The descriptor of CSV2000, a contract tag on a member other than a method, an instance constructor, a property or an indexer.
    /// </summary>
    public static readonly DiagnosticDescriptor ContractTagNotSupported = new(
        "CSV2000",
        LocalizedText.Create(nameof(Resources.CSV2000Title)),
        LocalizedText.Create(nameof(Resources.CSV2000Message)),
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A <precondition>, <postcondition> or <nothrow> tag documents something other than a method, an instance constructor, a property or an indexer, such as a static constructor, an operator, a field or a type without a primary constructor.",
        helpLinkUri: $"{HelpLinkBase}CSV2000.md");

    /// <summary>
    /// The descriptor of CSV2001, a malformed <c>&lt;precondition&gt;</c> tag.
    /// </summary>
    public static readonly DiagnosticDescriptor MalformedPrecondition = new(
        "CSV2001",
        LocalizedText.Create(nameof(Resources.CSV2001Title)),
        LocalizedText.Create(nameof(Resources.CSV2001Message)),
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A <precondition> tag is missing the condition or cref attribute, or has an attribute other than condition, cref and accessor.",
        helpLinkUri: $"{HelpLinkBase}CSV2001.md");

    /// <summary>
    /// The descriptor of CSV2002, a precondition exception that is not a type.
    /// </summary>
    public static readonly DiagnosticDescriptor ExceptionIsNotType = new(
        "CSV2002",
        LocalizedText.Create(nameof(Resources.CSV2002Title)),
        LocalizedText.Create(nameof(Resources.CSV2002Message)),
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The cref attribute of a <precondition> tag resolves to a symbol that is not a type, such as a namespace or a method.",
        helpLinkUri: $"{HelpLinkBase}CSV2002.md");

    /// <summary>
    /// The descriptor of CSV2003, an invalid exception type.
    /// </summary>
    public static readonly DiagnosticDescriptor InvalidExceptionType = new(
        "CSV2003",
        LocalizedText.Create(nameof(Resources.CSV2003Title)),
        LocalizedText.Create(nameof(Resources.CSV2003Message)),
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The cref attribute of a <precondition> tag resolves to a type that is not ArgumentException or a type that derives from it, or to a type that is less accessible than the method, the constructor or an accessor the tag applies to.",
        helpLinkUri: $"{HelpLinkBase}CSV2003.md");

    /// <summary>
    /// The descriptor of CSV2004, an invalid condition in a precondition.
    /// </summary>
    public static readonly DiagnosticDescriptor InvalidPreconditionCondition = new(
        "CSV2004",
        LocalizedText.Create(nameof(Resources.CSV2004Title)),
        LocalizedText.Create(nameof(Resources.CSV2004Message)),
        ContractsCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The condition attribute of a <precondition> tag is not a valid condition: an expression without side effects, convertible to bool, that any client of the method, the constructor or the accessor can evaluate before the call.",
        helpLinkUri: $"{HelpLinkBase}CSV2004.md");

    /// <summary>
    /// The descriptor of CSV2005, a malformed <c>&lt;postcondition&gt;</c> tag.
    /// </summary>
    public static readonly DiagnosticDescriptor MalformedPostcondition = new(
        "CSV2005",
        LocalizedText.Create(nameof(Resources.CSV2005Title)),
        LocalizedText.Create(nameof(Resources.CSV2005Message)),
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A <postcondition> tag is missing the condition attribute, or has an attribute other than condition and accessor.",
        helpLinkUri: $"{HelpLinkBase}CSV2005.md");

    /// <summary>
    /// The descriptor of CSV2006, an invalid condition in a postcondition.
    /// </summary>
    public static readonly DiagnosticDescriptor InvalidPostconditionCondition = new(
        "CSV2006",
        LocalizedText.Create(nameof(Resources.CSV2006Title)),
        LocalizedText.Create(nameof(Resources.CSV2006Message)),
        ContractsCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The condition attribute of a <postcondition> tag is not a valid condition: an expression without side effects, convertible to bool, that any client of the method, the constructor or the accessor can evaluate after the call, where result is the return value.",
        helpLinkUri: $"{HelpLinkBase}CSV2006.md");

    /// <summary>
    /// The descriptor of CSV2007, a description that does not end with a period.
    /// </summary>
    public static readonly DiagnosticDescriptor DescriptionWithoutPeriod = new(
        "CSV2007",
        LocalizedText.Create(nameof(Resources.CSV2007Title)),
        LocalizedText.Create(nameof(Resources.CSV2007Message)),
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The description of a <precondition> or <postcondition> tag does not end with a period. Trailing whitespace is ignored, and an empty description is not reported.",
        helpLinkUri: $"{HelpLinkBase}CSV2007.md");

    /// <summary>
    /// The descriptor of CSV2008, a malformed <c>&lt;nothrow&gt;</c> tag.
    /// </summary>
    public static readonly DiagnosticDescriptor MalformedNoThrow = new(
        "CSV2008",
        LocalizedText.Create(nameof(Resources.CSV2008Title)),
        LocalizedText.Create(nameof(Resources.CSV2008Message)),
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A <nothrow> tag has an attribute other than accessor, or content. The tag has no content other than whitespace.",
        helpLinkUri: $"{HelpLinkBase}CSV2008.md");

    /// <summary>
    /// The descriptor of CSV2009, a duplicate <c>&lt;nothrow&gt;</c> tag.
    /// </summary>
    public static readonly DiagnosticDescriptor DuplicateNoThrow = new(
        "CSV2009",
        LocalizedText.Create(nameof(Resources.CSV2009Title)),
        LocalizedText.Create(nameof(Resources.CSV2009Message)),
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A method, a constructor or an accessor is covered by more than one <nothrow> tag. Each tag after the first one is reported.",
        helpLinkUri: $"{HelpLinkBase}CSV2009.md");

    /// <summary>
    /// The descriptor of CSV2010, a <c>&lt;nothrow&gt;</c> tag that covers a code member also covered by <c>&lt;exception&gt;</c> tags.
    /// </summary>
    public static readonly DiagnosticDescriptor NoThrowWithExceptionTags = new(
        "CSV2010",
        LocalizedText.Create(nameof(Resources.CSV2010Title)),
        LocalizedText.Create(nameof(Resources.CSV2010Message)),
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A method, a constructor or an accessor is covered by both a <nothrow> tag and <exception> tags. Code declared not to throw cannot throw the exceptions that <exception> tags document, and the exceptions of its preconditions are documented by <precondition> tags.",
        helpLinkUri: $"{HelpLinkBase}CSV2010.md");

    /// <summary>
    /// The descriptor of CSV2011, an invalid <c>accessor</c> attribute.
    /// </summary>
    public static readonly DiagnosticDescriptor InvalidAccessor = new(
        "CSV2011",
        LocalizedText.Create(nameof(Resources.CSV2011Title)),
        LocalizedText.Create(nameof(Resources.CSV2011Message)),
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The accessor attribute of a <precondition>, <postcondition>, <nothrow> or <exception> tag is on a member other than a property or an indexer, has a value other than get or set, or names an accessor that the property or the indexer does not have.",
        helpLinkUri: $"{HelpLinkBase}CSV2011.md");

    /// <summary>
    /// The descriptor of CSV2012, an <c>&lt;invariant&gt;</c> tag on something other than a class that is not static or a structure.
    /// </summary>
    public static readonly DiagnosticDescriptor InvariantNotSupported = new(
        "CSV2012",
        LocalizedText.Create(nameof(Resources.CSV2012Title)),
        LocalizedText.Create(nameof(Resources.CSV2012Message)),
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "An <invariant> tag documents something other than a class that is not static or a structure, such as a member, a static class, an interface, an enum or a delegate. An invariant states a property of the instances of a type.",
        helpLinkUri: $"{HelpLinkBase}CSV2012.md");

    /// <summary>
    /// The descriptor of CSV2013, a malformed <c>&lt;invariant&gt;</c> tag.
    /// </summary>
    public static readonly DiagnosticDescriptor MalformedInvariant = new(
        "CSV2013",
        LocalizedText.Create(nameof(Resources.CSV2013Title)),
        LocalizedText.Create(nameof(Resources.CSV2013Message)),
        DocumentationCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "An <invariant> tag is missing its condition attribute, or has another attribute.",
        helpLinkUri: $"{HelpLinkBase}CSV2013.md");

    /// <summary>
    /// The descriptor of CSV2014, an invalid condition in an <c>&lt;invariant&gt;</c> tag.
    /// </summary>
    public static readonly DiagnosticDescriptor InvalidInvariantCondition = new(
        "CSV2014",
        LocalizedText.Create(nameof(Resources.CSV2014Title)),
        LocalizedText.Create(nameof(Resources.CSV2014Message)),
        ContractsCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The condition of an <invariant> tag is not a valid boolean expression on an instance of the type: it does not parse or bind, has a side effect, or uses base.",
        helpLinkUri: $"{HelpLinkBase}CSV2014.md");

    /// <summary>
    /// The descriptor of CSV2015, an <c>&lt;invariant&gt;</c> tag whose condition reads state that can change after construction.
    /// </summary>
    public static readonly DiagnosticDescriptor InvariantReadsMutableState = new(
        "CSV2015",
        LocalizedText.Create(nameof(Resources.CSV2015Title)),
        LocalizedText.Create(nameof(Resources.CSV2015Message)),
        ContractsCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The condition of an <invariant> tag uses, through this, a member that can change after the construction of the instance, or a static member that can change. In this version, an invariant reads only const and readonly fields, and properties without a set accessor whose get accessor has no body.",
        helpLinkUri: $"{HelpLinkBase}CSV2015.md");

    /// <summary>
    /// The descriptor of CSV2016, an <c>old</c> operator whose value is always the same as the value of its operand.
    /// </summary>
    public static readonly DiagnosticDescriptor SameOldValue = new(
        "CSV2016",
        LocalizedText.Create(nameof(Resources.CSV2016Title)),
        LocalizedText.Create(nameof(Resources.CSV2016Message)),
        ContractsCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The operand of an old operator in a <postcondition> tag always has the same value on entry and on exit: it is a constant, a parameter passed by value, or this in a class, or the postcondition is that of an iterator, which describes the state when the call returns. The old operator has no effect, and is most likely a mistake.",
        helpLinkUri: $"{HelpLinkBase}CSV2016.md");

    /// <summary>
    /// The descriptor of CSV2100, the tags that state the contract of a member when they are not in the configured order.
    /// </summary>
    public static readonly DiagnosticDescriptor ContractTagsOutOfOrder = new(
        "CSV2100",
        LocalizedText.Create(nameof(Resources.CSV2100Title)),
        LocalizedText.Create(nameof(Resources.CSV2100Message)),
        StyleCategory,
        DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: "The <precondition>, <exception>, <nothrow> and <postcondition> tags of a documentation comment are not in the order configured by the csharpv_contract_tag_order option.",
        helpLinkUri: $"{HelpLinkBase}CSV2100.md");

    /// <summary>
    /// The descriptor of CSV3000, an error found by the verification of the code contracts in the background.
    /// </summary>
    public static readonly DiagnosticDescriptor CodeContractError = new(
        "CSV3000",
        LocalizedText.Create(nameof(Resources.CSV3000Title)),
        LocalizedText.Create(nameof(Resources.CSV3000Message)),
        ContractsCategory,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The verification of the code contracts in the background found an error, such as a contract that could not be proved, or a feature that the verification does not support.",
        helpLinkUri: $"{HelpLinkBase}CSV3000.md");
}
