# Analyzer - Specification

This is the specification document for the C#V analyzer.

## Summary

This section is informative only. It provides some context.

C#V extends C# capabilities, but necessitates new error checking. For example, the boolean expression in a precondition can be invalid, with syntax errors or unknown identifiers.

The role of the analyzer is to detect and report these errors as soon as possible to the user, before they show up later in the tool chain.

C#V provides its own compiler. When the analyzer runs in the context of the C#V compiler some diagnostics are enabled. Otherwise, they are disabled because the standard compiler does not support the feature associated with the diagnostic.

The analyzer operates at four levels:
+ On regular C# code by providing extended analysis, such as detecting undocumented exceptions.
+ On regular C# code where the standard Roslyn compiler tolerates elements, such as the `<precondition>` documentation tag, but performs no check on them.
+ On C#V extensions such as the new `result` keyword, and the `implies` and `old` operators.
+ On the code contracts themselves, in the IDE, by reporting the errors found when they are verified in the background.

## Architecture

The analyzer is a regular Roslyn analyzer, with an assembly to analyze the code, and another to provide code fixes.

Both assemblies are built twice, for two versions of Roslyn, and the analyzer package has a folder for each build:
+ `analyzers/dotnet/roslyn5.3/cs`, for the compilers from version 5.3 to version 5.11. Version 5.3 is the minimum version of the compiler: an older one loads no analyzer from the package, and reports nothing.
+ `analyzers/dotnet/roslyn5.12/cs`, for the compilers from version 5.12, the first one that supports C# 15. Only this build handles union declarations.

The SDK passes to the compiler the files of the folder with the highest version that is not newer than the compiler. It also passes those of `analyzers/dotnet/cs`, whatever the compiler, so the analyzer package has nothing in that folder. Except for unions, the two builds report the same diagnostics. The extension for Visual Studio has the build for Roslyn 5.12 only, and requires Visual Studio 18.12 or later.

The analyzer requires the project to set `GenerateDocumentationFile` to `true`. All diagnostics except [CSV1003](#csv1003-local-variable-result-is-not-the-return-value), [CSV1004](#csv1004-the-cv-compiler-requires-generatedocumentationfile) and [CSV3000](#csv3000-code-contract-error) examine documentation comments, which the compiler parses as XML only when this property is set. Otherwise, the compiler treats them as regular comments, and these diagnostics report nothing. The verification reported by [CSV3000](#csv3000-code-contract-error) reads the contracts from documentation comments too, and then runs without them. With the C#V compiler, [CSV1004](#csv1004-the-cv-compiler-requires-generatedocumentationfile) warns that the property is not set.

To be able to run diagnostics, the analyzer requires code contract files, available in the [Contract Catalog][contract-catalog-spec] package. The content of these files is embedded in the catalog assembly, so that no access to file is necessary.

The compiler loads the dependencies of an analyzer only from the files passed to it as analyzers, never from the dependencies of the analyzer package or from the references of the project. The analyzer package therefore bundles, in the folder of each build, the catalog assemblies and their dependencies: `CSharpV.ContractCatalog`, `CSharpV.ContractCatalog.ReaderWriter`, `CSharpV.DataModel`, `CSharpV.DataModelExtensions` and `Microsoft.Bcl.HashCode`. It also bundles the CAWD analyzer library and the CAWD interface library it uses, described in the [Verification In The Background](#verification-in-the-background) section: `CSharpV.Cawd.Analyzer` and `CSharpV.Cawd.Interface`. Assemblies provided by the compiler, such as `System.Collections.Immutable`, `System.Memory` and `System.Text.Json`, are not bundled. The bundled files are the same in both folders.

To use a more recent catalog without a new version of the analyzer, a project references the `C-Sharp-V.ContractCatalog.Analyzer` package, which contains the same assemblies in its own `analyzers/dotnet/cs` folder. When several versions of an assembly are passed to the compiler as analyzer files, the compiler loads the highest version for all analyzers, so the analyzer uses the most recent catalog available. This requires that:
+ The catalog assemblies and their dependencies stay backward compatible within a major version.
+ All C#V analyzers and catalog packages used in a project share the same major version, since the compiler would load a more recent major version just as well.

All diagnostic identifiers begin with the CSV prefix followed by a number in the thousands. Ex: CSV1002.

Each diagnostic belongs to one of four categories:
+ `Documentation`, for diagnostics that check what an XML documentation comment states or how it is written.
+ `Contracts`, for diagnostics that check whether a code contract is valid.
+ `Naming`, for diagnostics that check names that can be misread.
+ `Style`, for diagnostics that check how an XML documentation comment is laid out, without changing what it states.

The following table lists the diagnostics with their category, their default severity, whether they have a code fix, the compilers they run on, as described in [Recognizing The C#V Compiler](#recognizing-the-cv-compiler), and their help page.

Diagnostic | Category | Severity | Code fix | Compilers | Help
-----------|----------|----------|----------|----------|-----
[CSV1000](#csv1000-tag-exception-is-obsolete) | Documentation | Warning | Yes | C#V only | [CSV1000.md](CSV1000.md)
[CSV1001](#csv1001-method-may-throw-undocumented-exception) | Documentation | Warning | No | All | [CSV1001.md](CSV1001.md)
[CSV1002](#csv1002-method-is-documenting-an-exception-it-cannot-throw) | Documentation | Warning | No | All | [CSV1002.md](CSV1002.md)
[CSV1003](#csv1003-local-variable-result-is-not-the-return-value) | Naming | Warning | No | C#V only | [CSV1003.md](CSV1003.md)
[CSV1004](#csv1004-the-cv-compiler-requires-generatedocumentationfile) | Documentation | Warning | No | C#V only | [CSV1004.md](CSV1004.md)
[CSV1005](#csv1005-method-declared-not-to-throw-may-throw) | Documentation | Warning | No | All | [CSV1005.md](CSV1005.md)
[CSV2000](#csv2000-contract-tag-not-supported-on-this-member) | Documentation | Warning | No | All | [CSV2000.md](CSV2000.md)
[CSV2001](#csv2001-malformed-precondition) | Documentation | Warning | No | All | [CSV2001.md](CSV2001.md)
[CSV2002](#csv2002-exception-is-not-a-type) | Documentation | Warning | No | All | [CSV2002.md](CSV2002.md)
[CSV2003](#csv2003-invalid-exception-type) | Documentation | Warning | No | All | [CSV2003.md](CSV2003.md)
[CSV2004](#csv2004-invalid-condition-in-precondition) | Contracts | Warning | No | C#V only | [CSV2004.md](CSV2004.md)
[CSV2005](#csv2005-malformed-postcondition) | Documentation | Warning | No | All | [CSV2005.md](CSV2005.md)
[CSV2006](#csv2006-invalid-condition-in-postcondition) | Contracts | Warning | No | C#V only | [CSV2006.md](CSV2006.md)
[CSV2007](#csv2007-description-should-end-with-a-period) | Documentation | Warning | No | All | [CSV2007.md](CSV2007.md)
[CSV2008](#csv2008-malformed-nothrow) | Documentation | Warning | No | All | [CSV2008.md](CSV2008.md)
[CSV2009](#csv2009-duplicate-nothrow) | Documentation | Warning | No | All | [CSV2009.md](CSV2009.md)
[CSV2010](#csv2010-nothrow-with-exception-tags) | Documentation | Warning | No | All | [CSV2010.md](CSV2010.md)
[CSV2011](#csv2011-invalid-accessor) | Documentation | Warning | No | All | [CSV2011.md](CSV2011.md)
[CSV2012](#csv2012-invariant-tag-not-supported-on-this-member) | Documentation | Warning | No | All | [CSV2012.md](CSV2012.md)
[CSV2013](#csv2013-malformed-invariant) | Documentation | Warning | No | All | [CSV2013.md](CSV2013.md)
[CSV2014](#csv2014-invalid-condition-in-invariant) | Contracts | Warning | No | C#V only | [CSV2014.md](CSV2014.md)
[CSV2015](#csv2015-invariant-reads-mutable-state) | Contracts | Warning | No | C#V only | [CSV2015.md](CSV2015.md)
[CSV2016](#csv2016-old-value-is-the-same-as-the-current-value) | Contracts | Warning | No | C#V only | [CSV2016.md](CSV2016.md)
[CSV2100](#csv2100-contract-tags-out-of-order) | Style | Info | Yes | All | [CSV2100.md](CSV2100.md)
[CSV3000](#csv3000-code-contract-error) | Contracts | Warning | No | All | [CSV3000.md](CSV3000.md)

Each diagnostic has a help page in the `Doc` folder, named after its ID, such as [CSV1000.md](CSV1000.md). The page summarizes the section of this specification that describes the diagnostic, without the detailed rules, and explains how to fix it. Each descriptor sets `helpLinkUri` to the address of its page, `https://github.com/C-Sharp-V/Analyzer/blob/master/Doc/` followed by the name of the page, so that the diagnostic ID shown in the Visual Studio Error List is a link to the page. The repository is private for now: the link will open for users once the pages are made public.

The titles and messages of the diagnostics, and the title of the code fix, are read from resource files, so that Visual Studio shows them in the language of its user interface. English is the default language, used for any other language, and French (`fr`) is also provided, for every French culture. The words inserted in a message, such as the kind of member, are translated with it. The messages quoted in this specification are the English ones. The help pages are in English only, and the help link is the same in every language.

## Data Model

All classes representing objects manipulated by the analyzer are imported from the data model package, specified in [this document][data-model-spec]. The analyzer requires version 7.0.0 or later, the first one with the `ThrowBehavior` member of member contracts and with contracts that complete an inherited contract, and bundles it as described in the [Architecture](#architecture) section.

## New Tags

This section describes the new documentation tags that the analyzer supports. In practice the Roslyn compiler tolerates tags it doesn't know about, but the analyzer requires a precise definition.

The `<precondition>`, `<postcondition>` and `<nothrow>` tags, called contract tags, apply to methods, instance constructors, properties and indexers. Static constructors, finalizers, operators, conversion operators, events and fields are excluded. A tag on any of these members, or on a type, is reported by [CSV2000](#csv2000-contract-tag-not-supported-on-this-member). The exception is a type that has a primary constructor: its documentation comment is the documentation of the primary constructor, as stated in the [Standard Diagnostics](#standard-diagnostics) section, so its contract tags apply to the primary constructor.

The contract tags of a property or an indexer apply to its accessors, as described in the [Contract Tags On Properties And Indexers](#contract-tags-on-properties-and-indexers) section. In this specification, the *code member* of a contract tag is the member whose contract it states: the method, the constructor, or each accessor the tag applies to.

The `<invariant>` tag is not a contract tag: it applies to a type, and states a property of its instances, as described in [The `<invariant>` Tag](#the-invariant-tag) section. In the documentation comment of a type that has a primary constructor, it applies to the type, while the contract tags apply to the primary constructor.

The `<unverified>` tag is not a contract tag either: it excludes a type or a member from the verification, as described in [The `<unverified>` Tag](#the-unverified-tag) section.

The documentation comment of a member is made of the documentation comments before it that only white space separates. Any other comment or a directive ends it: the pieces before the last one are ignored, as the compiler does (CS1587). In the example below, the `<exception>` tag is not part of the documentation of `Read`:

```cs
/// <exception cref="System.IO.IOException">The file cannot be read.</exception>
// This comment separates the two documentation comments.
/// <summary>Reads the content of a file.</summary>
public static string Read(string path)
```

### The `<precondition>` Tag

This tag provides a way to document the preconditions a method, a constructor or an accessor requires.

Syntax:

`<precondition condition="expr" cref="type">description</precondition>`

or, on a property or an indexer:

`<precondition condition="expr" cref="type" accessor="get|set">description</precondition>`

where

`condition="expr"` is the text of a boolean expression. The given boolean expression must be valid in the context of any client call. This is defined more precisely in the [Condition Validity](#condition-validity) section. This attribute is required.

`cref="type"` is the type of the exception, written as in the `cref` attribute of an `<exception>` tag. The compiler resolves it like any `cref` attribute: the type arguments of a generic type can be written with braces, as in `InvalidValueException{T}`, or with escaped angle brackets, as in `InvalidValueException&lt;T&gt;`. The compiler reports a value it cannot parse (CS1584) or resolve (CS1574), and writes the resolved name in the documentation file, as in `cref="T:System.ArgumentException"`, or the value prefixed with `!:` if it cannot be resolved. The value must resolve to a type ([CSV2002](#csv2002-exception-is-not-a-type)), which must be `ArgumentException` or a type derived from it, and must be at least as accessible as the code member ([CSV2003](#csv2003-invalid-exception-type)). This attribute is required.

`accessor="get|set"` selects the accessor of a property or an indexer the precondition applies to, as described in the [Contract Tags On Properties And Indexers](#contract-tags-on-properties-and-indexers) section. This attribute is optional.

`description` is a description of the precondition and is optional.

Example:

```cs
public class DataBaseOperations
{
    /// <precondition condition="count >= 0" cref="ArgumentOutOfRangeException">
    /// The count must not be negative.
    /// </precondition>
    public static void ReadRecords(int count)
    {
        ...
    }
}
```

### The `<postcondition>` Tag

This tag provides a way to document the postconditions a method, a constructor or an accessor ensures.

Syntax:

`<postcondition condition="expr">description</postcondition>`

or, on a property or an indexer:

`<postcondition condition="expr" accessor="get|set">description</postcondition>`

where

`condition="expr"` is the text of a boolean expression. The given boolean expression must be valid in the context of any client call. This is defined more precisely in the [Condition Validity](#condition-validity) section. Note that as described in that section, the name `result` represents the return value of the method or of the `get` accessor. A constructor, and a `set` or `init` accessor, have no return value. The `old` operator gives the value of an expression on entry to the member, as in `Count == old Count + 1`. This attribute is required.

`accessor="get|set"` selects the accessor of a property or an indexer the postcondition applies to, as described in the [Contract Tags On Properties And Indexers](#contract-tags-on-properties-and-indexers) section. This attribute is optional.

`description` is a description of the postcondition and is optional.

Example:

```cs
public class MoreMath
{
    /// <postcondition condition="result >= 0">
    /// The result is never <see cref="float.NaN"/> and is non-negative.
    /// </postcondition>
    public static float Square(float value)
    {
        return float.IsNaN(value)
            ? 0
            : value * value;
    }
}
```

### The `<nothrow>` Tag

This tag declares that a method, a constructor or an accessor throws no exception other than those of its preconditions. It sets the `ThrowBehavior` member of the contract of the code member to `ThrowBehavior.NoThrow`, as specified in the [Data Model][data-model-spec].

Syntax:

`<nothrow/>`

or, on a property or an indexer:

`<nothrow accessor="get|set"/>`

The tag has no content, and no attribute other than `accessor` ([CSV2008](#csv2008-malformed-nothrow)), which selects the accessor of a property or an indexer the tag applies to, as described in the [Contract Tags On Properties And Indexers](#contract-tags-on-properties-and-indexers) section. A code member is covered by at most one `<nothrow>` tag ([CSV2009](#csv2009-duplicate-nothrow)), and a code member covered by a `<nothrow>` tag is covered by no `<exception>` tag ([CSV2010](#csv2010-nothrow-with-exception-tags)): the exceptions of its preconditions are documented by `<precondition>` tags.

The code of a constructor includes the code that runs as part of it, as defined in the [Standard Diagnostics](#standard-diagnostics) section: a constructor declared not to throw also declares that its constructor initializer and the initializers of the instance fields and properties it runs do not throw.

The exceptions that a code member can throw in any circumstances are out of scope: `OutOfMemoryException`, `StackOverflowException`, and any exception that derives from these types. `NullReferenceException` is not out of scope: a code member that can throw it, explicitly or by dereferencing a null reference, for example because an argument is not checked by a precondition, must not be covered by a `<nothrow>` tag.

Example:

```cs
public class MoreMath
{
    /// <precondition condition="values is not null" cref="ArgumentNullException">
    /// The values are required.
    /// </precondition>
    /// <nothrow/>
    public static int Count(int[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return values.Length;
    }
}
```

### The `<invariant>` Tag

This tag documents an invariant of a type: a condition that holds for every instance of the type once it is constructed.

Syntax:

`<invariant condition="expr">description</invariant>`

where

`condition="expr"` is the text of a boolean expression, evaluated on an instance of the type. Its validity is defined in the [Invariant Validity](#invariant-validity) section. This attribute is required.

`description` is a description of the invariant and is optional.

The tag is supported in the documentation comment of a class that is not static, including an abstract class and a record class, and of a structure, including a record structure ([CSV2012](#csv2012-invariant-tag-not-supported-on-this-member)). A type can have several `<invariant>` tags: its invariant is the conjunction of their conditions. The invariant of a class also applies to the classes that derive from it, directly or indirectly. For a partial type, the tags of all its parts apply.

The condition can read only state that doesn't change after the construction of the instance, or, in a class, state that only the code of the same assembly can change, such as a property with a `private` or `internal` `set` accessor ([CSV2015](#csv2015-invariant-reads-mutable-state)). Every constructor must establish the invariant, and the members that change this state, in the class or in other types, must keep it: the invariant can be broken between two assignments, but it must hold when the member calls another member and when it ends. The analyzer doesn't check this: the verification of the code contracts does (see [CSV3000](#csv3000-code-contract-error)). Invariants over other mutable state are a future feature (see [Invariants Over Mutable State](#invariants-over-mutable-state)).

The invariants of a type are not part of the code contract of the type in this version: AdptCore and the contract catalog don't represent them.

Example:

```cs
/// <summary>Represents the contract of an assembly.</summary>
/// <invariant condition="!Namespaces.IsDefault">
/// The list of namespaces is never the default value.
/// </invariant>
public record AssemblyContract(string Name, ImmutableArray<NamespaceContract> Namespaces)
{
    public ImmutableArray<NamespaceContract> Namespaces { get; init => field = value.IsDefault ? [] : value; } = Namespaces.IsDefault ? [] : Namespaces;
}
```

### The `<unverified>` Tag

This tag excludes a type or a member from the verification of the code contracts, and describes why.

Syntax:

`<unverified>description</unverified>`

or, without a description:

`<unverified/>`

where `description` is a free text that explains why the type or the member is not verified. It is not parsed or interpreted.

The tag can be put in the documentation comment of a type, of a method or of a property. An excluded type or member is not translated for the verification: the code that uses it is verified against its declaration and its contract tags, which are trusted. Its `<precondition>` tags remain obligations of its callers, its `<postcondition>` tags become assumptions that nothing proves, and its `<nothrow>` tag is honored. For a partial type, the tag on one of its parts excludes the whole type, and the types nested in an excluded type are excluded too. The rules that decide which types and members can be excluded, and how they are declared, are those of the Unverified Code section of the CAWD Translation Library specification.

The tag doesn't change the code contract of the type or the member, and the analyzer checks the contract tags of an excluded member as those of any other member. The diagnostics of the tag itself, such as a misplaced or duplicated tag, are a future feature: in this version, the analyzer doesn't report anything about it.

Example:

```cs
/// <summary>Converts a condition source to and from JSON.</summary>
/// <unverified>Only called by the System.Text.Json source generator.</unverified>
internal sealed class ConditionSourceJsonConverter : JsonConverter<ConditionSource>
{
}
```

### Contract Tags On Properties And Indexers

An accessor cannot have its own documentation comment (CS1587): the contract tags of the accessors of a property or an indexer are in the documentation comment of the property or the indexer. The `accessor` attribute selects the accessor a tag applies to.

Syntax:

`accessor="get"` or `accessor="set"`

The attribute is optional on the `<precondition>`, `<postcondition>`, `<nothrow>` and `<exception>` tags of a property or an indexer:
+ With the value `get`, the tag applies to the `get` accessor.
+ With the value `set`, the tag applies to the `set` or `init` accessor. An `init` accessor is treated like a `set` accessor: a precondition on `value` must be met wherever the property is assigned, in an object initializer or in a `with` expression.
+ Without the attribute, the tag applies to every accessor of the property or the indexer.

The value is compared case-sensitively. The attribute is valid only in the documentation of a property or an indexer, its value is `get` or `set`, and it names an accessor that the property or the indexer has ([CSV2011](#csv2011-invalid-accessor)).

The condition of a tag is not examined to choose the accessors it applies to. A condition that applies to several accessors must be valid for each of them, as described in the [Condition Validity](#condition-validity) section. For example, a precondition that uses `value` and has no `accessor` attribute is invalid on a property that has a `get` accessor, since `value` does not exist in the `get` accessor.

The `<nothrow>` and `<exception>` tags are considered per accessor: each accessor is covered by at most one `<nothrow>` tag ([CSV2009](#csv2009-duplicate-nothrow)), and an accessor covered by a `<nothrow>` tag is covered by no `<exception>` tag ([CSV2010](#csv2010-nothrow-with-exception-tags)). For example, `<nothrow accessor="get"/>` and `<exception accessor="set" cref="…">` are valid together, but `<nothrow/>` and `<exception accessor="set" cref="…">` are not, since the `<nothrow>` tag also applies to the `set` accessor.

The `accessor` attribute of an `<exception>` tag is a C#V extension. The compiler ignores it, like any attribute of a documentation tag it does not know.

Example:

```cs
public class RecordTable
{
    /// <summary>Gets or sets the record with the given key.</summary>
    /// <precondition condition="key is not null" cref="ArgumentNullException">
    /// The key is required.
    /// </precondition>
    /// <precondition condition="value is not null" cref="ArgumentNullException" accessor="set">
    /// The record is required.
    /// </precondition>
    /// <exception cref="KeyNotFoundException" accessor="get">
    /// No record has the given key.
    /// </exception>
    /// <nothrow accessor="set"/>
    /// <postcondition condition="result is not null" accessor="get">
    /// The record is never null.
    /// </postcondition>
    public Record this[string key]
    {
        get { ... }
        set { ... }
    }
}
```

A precondition of the primary constructor of a positional record is not checked by a `with` expression, which calls the `init` accessors of the properties of the record and bypasses the constructor. A precondition that must also be met in a `with` expression is written on a property declared explicitly, with `accessor="set"` or no `accessor` attribute.

## Recognizing The C#V Compiler

For some diagnostics the analyzer needs to know if the compiler is the regular Roslyn compiler, or the custom C#V compiler. This is done by checking the `build_property.build_with_csharpv` property in `AnalyzerConfigOptionsProvider.GlobalOptions`: if the property exists and its value is `true`, compared case-insensitively, then the compiler is C#V, otherwise it is not.

The analyzer only reads this property. The C#V compiler toolchain is responsible for it: it sets the MSBuild property `build_with_csharpv` to `true`, and declares it as a compiler-visible property, since an MSBuild property is visible to analyzers only if it is declared this way:

```xml
<PropertyGroup>
    <build_with_csharpv>true</build_with_csharpv>
</PropertyGroup>
<ItemGroup>
    <CompilerVisibleProperty Include="build_with_csharpv" />
</ItemGroup>
```

The standard toolchain does neither, so the analyzer sees the property as missing. Tests of the diagnostics that run only with the C#V compiler provide the property the same way when they build a project, or as the global analyzer config entry `build_property.build_with_csharpv = true` when they run the analyzer directly.

The table in the [Architecture](#architecture) section states which compilers each diagnostic runs on. A diagnostic runs on all compilers unless specified otherwise.

## Standard Diagnostics

These diagnostics are reported for regular C# code without considering C#V extensions, and are suitable for any C# program. Some of them run only with the C#V compiler, as stated in the table of the [Architecture](#architecture) section, but they don't make use of C#V extensions.

In [CSV1001](#csv1001-method-may-throw-undocumented-exception), [CSV1002](#csv1002-method-is-documenting-an-exception-it-cannot-throw) and [CSV1005](#csv1005-method-declared-not-to-throw-may-throw), a method is a code member, as defined in the [New Tags](#new-tags) section: a method, an instance constructor, or an accessor of a property or an indexer. Static constructors are excluded, since an exception thrown by a static constructor reaches callers as a `TypeInitializationException`.

The accessors of a property or an indexer share the documentation comment of the property, and each accessor is examined on its own, with the `<exception>` and `<nothrow>` tags that cover it, as described in the [Contract Tags On Properties And Indexers](#contract-tags-on-properties-and-indexers) section: a tag without an `accessor` attribute covers every accessor, `accessor="get"` covers the `get` accessor, and `accessor="set"` covers the `set` or `init` accessor. A tag whose `accessor` attribute is reported by [CSV2011](#csv2011-invalid-accessor) covers no accessor. The code of an accessor is its body or expression body: an auto-implemented accessor has no code, and the initializer of a property runs in the constructors, not in an accessor.

The code of a constructor includes the code that runs as part of it:
+ The constructor initializer, `: base(…)` or `: this(…)`.
+ The initializers of the instance fields and properties of the type, if the constructor does not call `: this(…)`. They run in every instance constructor that doesn't chain to another one.

Primary constructors are in scope. The code of a primary constructor is the call to the base type constructor in the base list, `: Base(…)`, and the initializers of the instance fields and properties of the type. Its documentation is the documentation comment of the type: the `<exception>` tags of the type document the primary constructor. The documentation of a partial constructor is that of its definition or of its implementation, and its code, including the constructor initializer, is that of its implementation. A type without a primary constructor has no code that its `<exception>` tags could document, so [CSV1002](#csv1002-method-is-documenting-an-exception-it-cannot-throw) reports each of them.

In the messages of the diagnostics of this section, the code is named after its kind and name: `Method 'Read'` for a method, `Constructor 'Reader'` for a constructor, including a primary constructor, and, for the `<exception>` tags of a type without a primary constructor, the kind of the type followed by its name, such as `Class 'Reader'`. An accessor is named after its kind and the property or the indexer: `Getter of property 'Count'`, `Setter of property 'Count'`, `Init accessor of property 'Name'`, or `Getter of indexer 'this[string]'`, where an indexer is named `this` followed by the types of its parameters. The same names are used in lowercase, such as `method 'Read'` or `getter of property 'Count'`, when they do not begin the message.

### CSV1000: `Tag <exception> is obsolete`

This diagnostic is reported for any `<exception>` tag of a member that supports contract tags, as stated in the [New Tags](#new-tags) section, for which the `cref` attribute value resolves to `ArgumentException` or a type that derives from it. It is not reported on other members, such as operators or static constructors, or on a type without a primary constructor, since `<precondition>` is not supported on them. It is reported on the `cref` attribute.

```cs
/// <exception cref="System.ArgumentNullException">x must not be null.</exception> // CSV1000: Tag 'exception' for 'ArgumentNullException' is obsolete, use 'precondition' instead
```

A code fix converts the `<exception>` tag to a `<precondition>` tag. The `cref` attribute and its value are kept, and so are the `accessor` attribute, if any, and the description. If the tag already has a `condition` attribute, it is kept, and no other one is added. Otherwise, a `condition` attribute is added before the `cref` attribute, and its value is generated from the description when the description matches a known pattern, as stated below. When it does not, the `condition` attribute is left empty: [CSV2004](#csv2004-invalid-condition-in-precondition) then reports it until the user writes the condition. The code fix is not offered if the tag has no end tag, since it then extends to the end of the comment.

The condition is generated by `PatternList.TryConvert` of the [ADPT pattern library][adpt-pattern-spec], with the pattern list of the project:
+ If one of the additional files of the project (`AdditionalFiles` items) is named `CSharpV.Patterns.json`, case ignored, in any folder, the list is read from the first such file. This file is a pattern file, in the format specified by the pattern library, and its list replaces the default list, as a pattern file given to the ADPT command line tool with `--patterns` does. A project that needs the default patterns as well copies them in its file.
+ Otherwise, or if the file is not a valid pattern file, the list is the default list of the library, `PatternList.Default`, which is also the list of the ADPT command line tool when no pattern file is given. A file is not valid if `PatternFile.LoadAsync` throws `JsonException`, or if `PatternList.TryCreate` finds a problem in its entries. A code fix cannot report a problem, so the file is ignored without notice.

```xml
<ItemGroup>
    <AdditionalFiles Include="CSharpV.Patterns.json" />
</ItemGroup>
```

The arguments of `TryConvert` are:
+ The description: the `<exception>` element as returned by `ISymbol.GetDocumentationCommentXml` for the documented member, the method, the constructor, the type with a primary constructor, the property or the indexer. This is the element as the compiler writes it in the documentation file, with `cref` values resolved, so that a description gives the same condition as in the core library. The element is the top-level `<exception>` element at the same position among the top-level `<exception>` elements as the tag in the source. If the comment is not well-formed XML, the compiler does not return its elements, and the condition is left empty.
+ The parameters: the names of the parameters of the code members that the tag covers, according to its `accessor` attribute, that all these code members have. These are the parameters of a method or a constructor, and of a primary constructor for a type. For a property or an indexer, the `value` parameter is one of them only if the tag covers the `set` or `init` accessor alone, such as with `accessor="set"`, since a condition that covers the `get` accessor too must be valid in it. If the tag covers no code member, because its `accessor` attribute selects an accessor that does not exist, the condition is left empty.
+ The receiver: the name of the parameter of the extension block, for a member of an extension block, and the empty string otherwise. The first parameter of a classic extension method, declared with `this`, is an ordinary parameter.

The generated condition is escaped to be written between the double quotes of the attribute: `&` is written `&amp;`, `<` is written `&lt;` and `"` is written `&quot;`.

```cs
/// <exception cref="System.ArgumentNullException">x must not be null.</exception> // CSV1000: Tag 'exception' for 'ArgumentNullException' is obsolete, use 'precondition' instead
```

becomes, since the description matches no known pattern:

```cs
/// <precondition condition="" cref="System.ArgumentNullException">x must not be null.</precondition>
```

and in a method `Check(string x, string y)`:

```cs
/// <exception cref="System.ArgumentNullException"><paramref name="x"/> or <paramref name="y"/> is <see langword="null"/>.</exception> // CSV1000: Tag 'exception' for 'ArgumentNullException' is obsolete, use 'precondition' instead
```

becomes:

```cs
/// <precondition condition="x is not null &amp;&amp; y is not null" cref="System.ArgumentNullException"><paramref name="x"/> or <paramref name="y"/> is <see langword="null"/>.</precondition>
```

The code fixes run only in an IDE, which provides `System.Text.Json`, used by the pattern library to read its default patterns: the package bundles the pattern library, but not `System.Text.Json`.

### CSV1001: `Method may throw undocumented exception`

This diagnostic only applies to methods that contain at least one documentation tag already. The `///` comment is not sufficient: the documentation must include one of the tags described in the [Annex D Documentation comments][csharp-definition-annex-d] page. The documentation of an accessor is the documentation comment of its property or indexer.

It looks for `throw` statements and `throw` expressions in a method. For such a given exception it checks:
+ Whether the exception, or one of its base types, is documented in an `<exception>` tag that covers the method. On a method or a constructor, every `<exception>` tag covers it. On a property or an indexer, the tags that cover an accessor are chosen by their `accessor` attribute, as stated in the introduction of this section.
+ If not documented it checks whether the exception can escape the method.

The type of the exception is the static type of the thrown expression. If that type is a type parameter, its effective base class is used. A `throw;` statement rethrows the exception of the enclosing `catch` clause, and its type is the type declared by that clause, or `Exception` if the clause declares none.

`throw` statements and expressions inside a lambda, an anonymous method or a local function are not considered for the enclosing method, since they run only when the function is invoked, and [CSV1001](#csv1001-method-may-throw-undocumented-exception) does not follow calls.

Unreachable `throw` statements and expressions are not considered either, since they never run. A `throw` statement is unreachable when its start point is, according to the C# rules of reachability, such as after a `return` statement or in the body of `if (false)`. A `throw` expression is unreachable when the statement that contains it is. A `throw` expression outside a statement, such as in a field initializer, an expression body or the base call of a primary constructor, runs whenever the code runs.

An exception can escape the method unless a `catch` clause stops it, according to the [Exception Escape](#exception-escape) rules below.

The `<inheritdoc>` tag is not resolved: an exception documented only in the inherited documentation is reported as undocumented.

This diagnostic is not reported for a method that is covered by a `<nothrow>` tag and by no `<exception>` tag: [CSV1005](#csv1005-method-declared-not-to-throw-may-throw) reports its `throw` statements and expressions instead.

The diagnostic is reported for all undocumented exceptions that can escape, but only once per exception type and per method. It is reported on the first reachable `throw` statement or expression of that type in the method, in source order, on the whole statement or expression. Its message names the method, the constructor or the accessor, and the type of the exception.

```cs
/// <summary>Reads the content of a file.</summary>
public static string Read(string path)
{
    if (!File.Exists(path))
        throw new IOException("The file does not exist."); // CSV1001: Method 'Read' may throw 'IOException', which is not documented

    return File.ReadAllText(path);
}
```

Each accessor of a property or an indexer is checked on its own. In the example below, the `<exception>` tag covers only the `get` accessor, so the exception of the `set` accessor is not documented.

```cs
/// <summary>Gets or sets the content of the file.</summary>
/// <exception cref="System.IO.IOException" accessor="get">The file cannot be read.</exception>
public string Content
{
    get => File.Exists(Path) ? File.ReadAllText(Path) : throw new IOException("The file does not exist.");
    set => throw new IOException("The file is read-only."); // CSV1001: Setter of property 'Content' may throw 'IOException', which is not documented
}
```

Exceptions `OutOfMemoryException`, `StackOverflowException`, and any exception that derives from these types, are ignored. They are not checked to see if documented, thrown, or caught. `ArgumentException` and any exception that derives from it are ignored in the same way.

The reason `ArgumentException` is ignored is that presumably it will be converted at some point to a precondition, under [CSV1000](#csv1000-tag-exception-is-obsolete). The purpose of [CSV1001](#csv1001-method-may-throw-undocumented-exception) is to handle other exceptions that may have been forgotten in the documentation.

The root type `Exception` is also ignored, but (obviously) its descendants are not. A `throw` of `Exception` itself is not checked, and `<exception cref="System.Exception">` does not document any exception. A `catch (Exception)` clause still catches all exceptions.

#### Exception Escape

An exception of type `E` thrown at some point of a method can escape the method unless a `catch` clause stops it. The rules are as follows:
+ Only the `catch` clauses of a `try` statement whose `try` block contains the point are considered. An exception thrown in a `catch` or `finally` block is not handled by the clauses of the same `try` statement, only by those of enclosing `try` statements.
+ The clauses are examined in order, and the first one that catches `E` handles it. A clause catches `E` if it declares no type, or if it declares `E` or a base type of `E`, and if it has no `when` filter.
+ A clause with a `when` filter, or that declares a type derived from `E`, catches only some exceptions of type `E`. It is skipped, and the following clauses are examined, as if it did not catch `E`.
+ If the clause that handles `E` contains a reachable `throw;` statement, or a reachable `throw` statement or expression that throws its exception variable, even in parentheses, `E` escapes from this clause. A `throw;` statement in a `catch` clause nested in this one rethrows the exception of the nested clause, and doesn't count. It is then examined in the same way against the enclosing `try` statements.
+ A `throw` of a new exception in a `catch` clause is a separate `throw`, checked on its own.
+ If no clause of a `try` statement handles `E`, it is examined against the enclosing `try` statements. If there are none, `E` escapes the method.
+ A `finally` block never stops an exception.

### CSV1002: `Method is documenting an exception it cannot throw`

This diagnostic is reported on the `cref` attribute of each `<exception>` tag that fails the check.

It is not reported for a method without a body, such as an abstract method or accessor, a method or an accessor of an interface without a default implementation, or an `extern` method or accessor: the exceptions it documents are thrown by implementations that the analyzer does not see. For a partial method or a partial property, the code is the code of its implementation. An auto-implemented accessor is not in this case: it has no code, and cannot throw any exception.

```cs
/// <summary>Computes the sum of two values.</summary>
/// <exception cref="System.IO.FileNotFoundException">The file does not exist.</exception> // CSV1002: Method 'Sum' documents 'FileNotFoundException', which it cannot throw
public static int Sum(int a, int b) => a + b;
```

On a property or an indexer, an `<exception>` tag is checked against the accessors it covers, as stated in the introduction of this section, and the diagnostic is reported only if none of them can throw the exception. A tag without an `accessor` attribute, as in the usual .NET documentation, doesn't say which accessor throws the exception: it is valid if any accessor can throw it. An accessor without a body, as described above, is assumed to throw it. The diagnostic is reported once per tag. Its message names the accessor if the tag covers only one, and the property or the indexer otherwise. A tag that covers no accessor is not checked.

```cs
/// <summary>Gets or sets the content of the file.</summary>
/// <exception cref="System.IO.IOException" accessor="get">The file cannot be written.</exception> // CSV1002: Getter of property 'Content' documents 'IOException', which it cannot throw
public string Content
{
    get => Text;
    set => File.WriteAllText(Path, value);
}
```

To fix the diagnostic, name the accessor that can throw the exception, with `accessor="set"`, or remove the attribute.

In this rule, a *call* is any code that runs a member, explicitly or implicitly:
+ Method invocations, including extension methods, local functions and lambdas.
+ Object creation (constructors), and constructor initializers, `: base(…)` or `: this(…)`, including the implicit call to the base type constructor of a constructor that has no initializer, and the call to the base type constructor of a primary constructor. The constructor of `object` does nothing, so calling it, explicitly or implicitly, is not a call.
+ Property and indexer accesses, including with an implicit index or range such as `list[^1]`. An access calls the accessors it uses:
  * The `set` or `init` accessor when it is assigned: the left side of a simple assignment `=`, including in an object initializer or a `with` expression, or an element of the left side of a deconstruction.
  * Both accessors with a compound assignment, such as `+=` or `??=`, and with the increment and decrement operators.
  * The `get` accessor in all other cases.
  * A property or an indexer that returns a reference has no setter: all its accesses call its `get` accessor.
+ Event `add`, `remove` and invocation.
+ User-defined operators and conversions, including the conversions of the left operand of `??`, of the target of a compound assignment, of the iteration variable of a `foreach`, and of the elements of a tuple. The conversions made by `++` and `--` on a type that has no such operator are not known, so the operation is treated as a call with no known target.
+ Operations on a `dynamic` value: operators, conversions from `dynamic` and `await`, in addition to invocations and member accesses. They are treated as calls with no known target.
+ Implicit calls:
  * `GetEnumerator`, `MoveNext` and `Current` in `foreach`, and `GetAsyncEnumerator`, `MoveNextAsync` and `Current` in `await foreach`.
  * `Dispose` in `using` and `foreach`, and `DisposeAsync` in `await using` and `await foreach`.
  * `GetAwaiter` and `GetResult` in `await`.
  * `Monitor.Enter` and `Monitor.Exit` in `lock`, or the `Lock` type methods when locking on a `System.Threading.Lock`.
  * `Deconstruct` in deconstructions.
  * The `Count` or `Length` property and the indexer in a list pattern such as `[1, ..]`, and the `Slice` method, or `Substring` for a string, in a slice pattern that has a subpattern, such as `.. var rest`.
  * The enumeration of a spread element, such as `.. items`. The members it runs are not known, so it is treated as a call with no known target, except for an array, whose enumeration throws nothing: only a user-defined conversion of its elements is then a call.
  * The user-defined operators in the comparison of two tuples with `==` or `!=`. They are not known either, so the comparison is treated as a call with no known target, unless all elements of both tuples are numbers, `bool`, `char`, `string`, `object`, enums, nullable values of these types, or tuples of them.
  * `Add` in collection initializers.
  * The formatting of a value in an interpolated string such as `$"{value}"`, or in a string concatenation with `+` or `+=`. The member that runs, such as `ToString`, is not known, so it is treated as a call with no known target, unless the value is a constant, or a number, `bool`, `char`, `string`, an enum, or a nullable value of these types, without a format string.
  * `GetPinnableReference` in a `fixed` statement, treated as a call with no known target. Pinning an array or a string, or taking an address, calls nothing.
  * The clone method in a `with` expression on a record.
  * The handler methods of an interpolated string handler, such as `AppendLiteral` and `AppendFormatted`.

A local function or a lambda is treated as a `private` member. A delegate invocation or a function pointer invocation has no known target and is treated as a call to a non-private member not found in the contract catalog.

It checks all `<exception>` documentation tags in a method and for each of them makes sure that one of these conditions holds true:
+ There is a call to a member that is not `private`. In this case:
  * The analyzer uses the contract catalog to find the member contract, and uses its effective contract, as specified in the [Effective Contracts](#effective-contracts) section. If the contract is found and the `ThrowBehavior` member of its effective contract is `ThrowBehavior.NoThrow`, the member can only throw the exceptions of the preconditions of its effective contract: if the exception is not one of them, the analyzer assumes the member cannot throw it.
  * Otherwise, the member could throw the exception, and that's all we need to know. This includes an effective contract whose `ThrowBehavior` member is `ThrowBehavior.Unspecified` or `ThrowBehavior.MayThrow`, since its list of exceptions is not necessarily exhaustive, as stated in the [Data Model][data-model-spec].
+ There is a call to a `private` member and we can prove it can throw it (the diagnostic then checks members recursively). The code of a partial method, property, indexer, event or constructor is that of its implementation.
+ The method contains a `throw` statement or expression, or other elements that can throw it:
  * Division and remainder (`/`, `%`, `/=`, `%=`) with an integral or `decimal` divisor (`DivideByZeroException`), unless the divisor is a constant other than zero. Floating-point division does not throw.
  * Arithmetic and explicit numeric conversions in a checked context: a `checked` expression or statement, or the whole project when `CheckForOverflowUnderflow` is set (`OverflowException`).
  * `decimal` arithmetic and explicit conversions to or from `decimal`, in any context (`OverflowException`).
  * Division and remainder of `int` or `long` by `-1`, in any context, since `int.MinValue / -1` and `long.MinValue / -1` overflow (`OverflowException`). Unless the divisor is a constant other than `-1`, any `int` or `long` division or remainder can throw it.
  * Array creation with a size that is not a constant, since a negative size throws (`OverflowException`).
  * Array element access, including with an index from end such as `^1` (`IndexOutOfRangeException`). An indexer access, including on `Span<T>` or `List<T>`, is a call.
  * Inline array element access with an index that is not a constant (`IndexOutOfRangeException`), or with a range (`ArgumentOutOfRangeException`). The compiler checks a constant index.
  * Assignment of an element of an array whose element type is a reference type, since array covariance allows the array to have a more derived element type (`ArrayTypeMismatchException`).
  * Explicit reference conversions and unboxing, including the implicit conversion to the iteration variable type of a `foreach` (`InvalidCastException`). The `as` and `is` operators do not throw.
  * Explicit conversion from a nullable value type `T?` to `T` (`InvalidOperationException`).
  * Explicit conversion of an element of a tuple (`OverflowException`, `InvalidCastException` and `InvalidOperationException`, without distinction).
  * An index from end `^n`, unless `n` is a constant that is not negative (`ArgumentOutOfRangeException`).
  * A `switch` expression that does not handle all values of its input (`SwitchExpressionException`, which derives from `InvalidOperationException`).
  * Access to a static member, or creation of an instance, of a type that has a static constructor, or static field or property initializers (`TypeInitializationException`).

`NullReferenceException` is never reported by this rule: an `<exception cref="System.NullReferenceException">` tag is ignored, since almost any member access or invocation can throw it.

Unsafe code is excluded from the list above: pointer operations, such as dereference, element access or arithmetic through a pointer, are treated as not throwing. Calls and `throw` statements or expressions in unsafe code are still taken into account.

When checking private members recursively, any member already encountered is treated as not throwing. The limit on recursion is a depth of 64: when reaching this depth private members are not checked and are treated as if not throwing.

Implementation note (informative): the maximum depth can be a property with an `internal` setter that only a test project can use, to set a lower limit that facilitates tests.

When checking for a particular exception both its base types and its descendants match the search: the `<exception>` tag could document a larger case or a more specific case for the exception.

For each case the diagnostic also checks that the exception can escape, according to the [Exception Escape](#exception-escape) rules of [CSV1001](#csv1001-method-may-throw-undocumented-exception): for example, a call to a non-private member inside a `try` block can only produce exceptions that are not caught, or that are rethrown.

The `<inheritdoc>` tag is not resolved. Only explicit `<exception>` tags are checked by this rule. The `cref` attribute of `<precondition>` tags is not checked either.

An `<exception cref="System.Exception">` tag is ignored: this rule does not check it, consistently with [CSV1001](#csv1001-method-may-throw-undocumented-exception) where it does not document any exception.

The contract of a member is looked up with the name and version of the referenced assembly that contains it, and the documentation comment ID of the member. If the catalog doesn't have contracts for that exact version of the assembly, the analyzer uses the closest lower version it has or, if there is none, the closest higher version.

The contract of an accessor is found in the contract of its property or indexer, looked up with the documentation comment ID of the property (`P:`), in the same way. The contract of a `get` accessor is the `GetterContract` member, and the contract of a `set` or `init` accessor is the `SetterContract` member. If the `InheritDoc` member of the property contract is `null` and the member for the accessor is `null` as well, the contract of the accessor is not found. Otherwise, the effective contract of the accessor is obtained as specified in the [Effective Contracts](#effective-contracts) section, and used as the contract of a method above: if its `ThrowBehavior` member is `ThrowBehavior.NoThrow`, the accessor can only throw the exceptions of its preconditions.

#### Effective Contracts

A member contract found in the contract catalog can complete the contract of an inherited member, as specified in the *Inherited Contracts* section of the [Data Model][data-model-spec]. The analyzer computes the effective contract of a method, or of an accessor, as follows:
+ If the method contract or property contract has no `InheritDoc` member, the effective contract is its own contract: the `Contract` member of a method contract, or the accessor contract of a property contract.
+ Otherwise, the analyzer finds the inherited member. When `InheritDoc` names no member, the inherited member is the member that the member overrides or, otherwise, the interface member that it implements. When it names a member, it is that member, and it must be of the same kind: a method for a method contract, and a property or an indexer for a property contract. The analyzer then looks up the contract of the inherited member in the contract catalog, and computes its effective contract recursively. The effective contract of the member combines this inherited contract with the member's own contract, its local contract, as specified in the [Data Model][data-model-spec]. For an accessor, both are the contracts of the same accessor.
+ If the inherited member is not found, is not of the same kind, has no contract in the catalog, or has already been met while computing the same effective contract, which happens with a cycle, the contract is not found. The analyzer does not use the local contract alone, since it only completes a contract that is unknown.

For this rule, the local contract matters in two ways:
+ `ThrowBehavior`: `ThrowBehavior.NoThrow` or `ThrowBehavior.MayThrow` in the local contract decides, and `ThrowBehavior.Unspecified` lets the inherited contract decide.
+ Preconditions: if the local contract has at least one precondition, the preconditions of the effective contract are those of the local contract, which replace the inherited ones. Otherwise, they are those of the inherited contract. The exceptions that the member can throw are those of the preconditions of the effective contract.

The conditions themselves are not used by this rule, so the analyzer does not need to match the parameters of the two members. As a consequence, the exception of a precondition that always holds, such as one whose condition is `true` and that only erases the inherited preconditions, is still counted as an exception the member can throw.

Calls to a non-private member not found in the contract catalog prevent reporting this diagnostic. This is intended, to avoid false positives. The analysis can be refined in a future version.

### CSV1003: `Local variable 'result' is not the return value`

This diagnostic is reported for an ordinary method that declares a local variable called `result`, and has a `return` statement whose expression is not the simple name of that local variable. In a postcondition, `result` is a keyword that represents the return value of the method, as described in [Condition Validity](#condition-validity), and a reader can mistake the local variable, which a condition cannot see, for it. It is reported whether or not the method has a `<postcondition>` tag.

The rule is:
+ The method is a method declaration with a block body. Constructors, accessors, operators, conversion operators, local functions, lambdas and methods without a block body are not checked.
+ The local variable is declared by a local declaration statement among the top-level statements of the body, including a declaration of several variables, a `using` declaration and a local constant. A variable called `result` introduced by something else holds the result of that construct and does not count: an `out` variable or a pattern variable, even in a top-level statement, the variable of a `catch`, `foreach`, `for`, `using` or `fixed` statement, a deconstruction, or a declaration in a nested block, a lambda or a local function. Names are compared by their value, so `@result` is also `result`.
+ Every `return` statement of the method with an expression is examined, at any depth, except those in a lambda or a local function, which return from that function. `return;` and `yield return` are not examined.
+ The expression returns the local variable if, once parentheses, the null-forgiving operator `!` and the `ref` of a `return ref` statement are removed, it is the simple name `result`. Otherwise, the diagnostic is reported on the `return` statement.

The analysis is only syntactic. The warning is a convenience: a case where it is not reported loses nothing, so the rule stays simple.

```cs
/// <postcondition condition="result >= 0">The result is not negative.</postcondition>
public static int Compute(int x)
{
    int result = x * x;
    return result + 1; // CSV1003: Method 'Compute' declares a local variable 'result' but returns another expression
}
```

### CSV1004: `The C#V compiler requires GenerateDocumentationFile`

This diagnostic is reported when the project is built with the C#V compiler, and the compiler does not parse documentation comments as XML. The compiler parses them only when it is called with the `/doc` option, which MSBuild passes when `GenerateDocumentationFile` is `true`. Otherwise, documentation comments are regular comments: the C#V compiler does not check conditions, and the diagnostics of the analyzer that examine documentation comments report nothing. The user selected the C#V compiler to get these checks, so the project is warned. With the regular compiler, a project that does not generate documentation is expected to get no documentation diagnostics, and nothing is reported.

The rule is:
+ The documentation mode of the parse options (`ParseOptions.DocumentationMode`) is not `Diagnose`. All the syntax trees of a compilation share the parse options of the project, so the mode is read from the first one, and nothing is reported for a compilation without syntax trees. This is the actual compiler setting: it also covers a project that sets `DocumentationFile` directly, and the analyzer does not read the MSBuild property.
+ The diagnostic is reported once per compilation, with no location, since it is about a project setting rather than a line of code. It is reported from a compilation action: in the IDE, it shows after a build, when the compiler runs the analyzer, or with full solution analysis, but not while editing.

The analyzer does not set `GenerateDocumentationFile` itself.

```
warning CSV1004: The C#V compiler checks contracts only if 'GenerateDocumentationFile' is set to 'true'
```

### CSV1005: `Method declared not to throw may throw`

This diagnostic applies to a method that is covered by at least one `<nothrow>` tag, well-formed or not, and by no `<exception>` tag. As stated in the introduction of this section, a method is a code member here: a method, an instance constructor, or an accessor of a property or an indexer. A method covered by both is reported by [CSV2010](#csv2010-nothrow-with-exception-tags) instead, and [CSV1001](#csv1001-method-may-throw-undocumented-exception) checks it as usual. A tag whose `accessor` attribute is reported by [CSV2011](#csv2011-invalid-accessor) covers no accessor.

It looks for `throw` statements and `throw` expressions in the method, and only for them. The code of a constructor includes its constructor initializer and the initializers it runs, as defined in the introduction of this section. The code of an accessor is its body or expression body: an auto-implemented accessor has no code, and the initializer of a property runs in the constructors, not in an accessor. Calls and other elements that can throw are not considered. The `throw` statements and expressions examined, and the type of their exception, are those of [CSV1001](#csv1001-method-may-throw-undocumented-exception): those inside a lambda, an anonymous method or a local function, and those that are unreachable, are not considered. The exception must be able to escape the method, according to the [Exception Escape](#exception-escape) rules.

The following exceptions are ignored:
+ `OutOfMemoryException`, `StackOverflowException`, and any exception that derives from these types, which are out of scope as stated in [The `<nothrow>` Tag](#the-nothrow-tag) section.
+ `ArgumentException` and any exception that derives from it, which are assumed to be thrown when a precondition is not met, as in [CSV1001](#csv1001-method-may-throw-undocumented-exception).

Unlike [CSV1001](#csv1001-method-may-throw-undocumented-exception), this diagnostic does not ignore a `throw` of the root type `Exception`, and neither does it ignore `NullReferenceException`.

The diagnostic is reported once per exception type, on the first reachable `throw` statement or expression of that type in the method, in source order, on the whole statement or expression. Its message names the method and the type of the exception.

```cs
/// <summary>Reads the content of a file.</summary>
/// <nothrow/>
public static string Read(string path)
{
    if (!File.Exists(path))
        throw new IOException("The file does not exist."); // CSV1005: Method 'Read' is declared not to throw, but may throw 'IOException'

    return File.ReadAllText(path);
}
```

## New Tags Diagnostics

These diagnostics are reported for C# code that uses the new C#V documentation tags: `<precondition>`, `<postcondition>`, `<nothrow>` and `<invariant>`, and the `accessor` attribute of the contract tags and of the `<exception>` tag.

In their messages, a code member is named as in the [Standard Diagnostics](#standard-diagnostics) section, such as `method 'Read'` or `getter of property 'Count'`.

When [CSV2004](#csv2004-invalid-condition-in-precondition) or [CSV2006](#csv2006-invalid-condition-in-postcondition) detects an error, there will be additional error messages (still unspecified) to help the user pinpoint the exact error. These messages, when specified and implemented, will be reported during the analysis as the condition text is parsed.

### CSV2000: `Contract tag not supported on this member`

This diagnostic is reported in any `<precondition>`, `<postcondition>` or `<nothrow>` tag that documents something other than a method, an instance constructor, a property or an indexer: a static constructor, a finalizer, an operator, a conversion operator, an event, a field, a type without a primary constructor, a union, an extension block, or any other member. It is also reported in these tags on any member of a union declaration. The documentation comment of a type with a primary constructor documents that constructor, and its tags are not reported. It is reported on the name of the tag in its start tag. The message names the kind of member in lowercase, such as `static constructor`, `operator` or `field`, or the kind of type, such as `class`, `struct`, `record`, `interface`, `enum` or `delegate`. An extension block has no name, and the message names it after the type of its receiver, such as `extension block 'string'`.

Contracts are not supported on the union declarations of C# 15 and their members. The message names the union `union`, followed by its name. It names a method, an instance constructor, a property or an indexer of a union `union member`, followed by its name, and another member as in any other type. A type nested in a union is not a member of the union in this sense: its contracts are supported. So are those of a class or a structure with the `Union` attribute, which is not a union declaration. Since the contracts of a union member are not supported, [CSV1000](#csv1000-tag-exception-is-obsolete) and [CSV1005](#csv1005-method-declared-not-to-throw-may-throw) are not reported on it. The other standard diagnostics are. This requires the build for Roslyn 5.12, as described in the [Architecture](#architecture) section.

When this diagnostic is reported for a tag, no other diagnostic of this section is reported for that tag.

```cs
/// <precondition condition="count >= 0" cref="System.ArgumentOutOfRangeException">The count must not be negative.</precondition> // CSV2000: Tag 'precondition' is not supported on field 'Count', only on methods, constructors, properties and indexers
public static readonly int Count = 0;
```

### CSV2001: `Malformed precondition`

This diagnostic is reported in any `<precondition>` tag that is malformed, according to the [Malformed Contract Tags](#malformed-contract-tags) rules. The required attributes are `condition` and `cref`, the `accessor` attribute is allowed, and no other attribute is allowed. The `accessor` attribute is allowed whatever the member and the value: [CSV2011](#csv2011-invalid-accessor) checks them.

When this diagnostic is reported for a tag, [CSV2002](#csv2002-exception-is-not-a-type), [CSV2003](#csv2003-invalid-exception-type) and [CSV2004](#csv2004-invalid-condition-in-precondition) are not reported for that tag.

```cs
/// <precondition cref="System.ArgumentNullException">x must not be null.</precondition> // CSV2001: Precondition is missing the 'condition' attribute
/// <precondition condition="x is not null">x must not be null.</precondition> // CSV2001: Precondition is missing the 'cref' attribute
/// <precondition condtion="x is not null" cref="System.ArgumentNullException">x must not be null.</precondition> // CSV2001: Precondition has an unknown 'condtion' attribute
```

In the last example, the `condition` attribute is also missing, but only the first problem is reported.

### CSV2002: `Exception is not a type`

This diagnostic is reported in any `<precondition>` tag for which the `cref` attribute value resolves to a symbol that is not a type, such as a namespace or a method. It is reported on the `cref` attribute.

```cs
/// <precondition condition="x is not null" cref="string.IsNullOrEmpty">x must not be null.</precondition> // CSV2002: Precondition exception 'string.IsNullOrEmpty' does not resolve to a type
```

A value that the compiler cannot parse or resolve is not reported: the compiler already reports it, with CS1584 or CS1574. When this diagnostic or one of these compiler warnings applies to a tag, [CSV2003](#csv2003-invalid-exception-type) is not reported for that tag.

### CSV2003: `Invalid exception type`

This diagnostic is reported in any `<precondition>` tag for which the `cref` attribute value resolves to a type that is not `ArgumentException` or a type that derives from it. It is reported on the `cref` attribute.

```cs
/// <precondition condition="x is not null" cref="Exception">x must not be null.</precondition> // CSV2003: Precondition exception type 'Exception' does not derive from 'ArgumentException'
```

It is also reported when the type is less accessible than the code member, taking the accessibility of containing types into account, since a client of the code member could not see or catch the exception. The accessibility of an accessor is that of its own modifier, as in `private set`, or else that of its property or indexer. An explicit interface implementation has the accessibility of the interface member it implements, restricted by the accessibility of the type that contains it. When the tag applies to several accessors, it is checked against each of them, and reported once, naming the first accessor for which the check fails, the `get` accessor before the `set` or `init` accessor.

```cs
internal class InvalidCountException : ArgumentException { ... }

/// <precondition condition="count >= 0" cref="InvalidCountException">The count must not be negative.</precondition> // CSV2003: Precondition exception type 'InvalidCountException' is less accessible than method 'ReadRecords'
public static void ReadRecords(int count)
```

### CSV2004: `Invalid condition in precondition`

This diagnostic is reported for any `<precondition>` tag for which the `condition` attribute value is not a valid condition, according to the [Condition Validity](#condition-validity) section. It is reported on the `condition` attribute.

```cs
/// <precondition condition="x is whatever" cref="System.ArgumentNullException">x must not be null.</precondition> // CSV2004: Precondition 'x is whatever' is not a valid condition
/// <precondition condition="count++ > 0" cref="System.ArgumentOutOfRangeException">The count must be positive.</precondition> // CSV2004: Precondition 'count++ > 0' is not a valid condition
```

### CSV2005: `Malformed postcondition`

This diagnostic is reported in any `<postcondition>` tag that is malformed, according to the [Malformed Contract Tags](#malformed-contract-tags) rules. The only required attribute is `condition`, the `accessor` attribute is allowed, as in [CSV2001](#csv2001-malformed-precondition), and no other attribute is allowed.

When this diagnostic is reported for a tag, [CSV2006](#csv2006-invalid-condition-in-postcondition) is not reported for that tag.

```cs
/// <postcondition>The result is not negative.</postcondition> // CSV2005: Postcondition is missing the 'condition' attribute
/// <postcondition condition="result >= 0" cref="System.ArgumentException">The result is not negative.</postcondition> // CSV2005: Postcondition has an unknown 'cref' attribute
```

### CSV2006: `Invalid condition in postcondition`

This diagnostic is reported for any `<postcondition>` tag for which the `condition` attribute value is not a valid condition, according to the [Condition Validity](#condition-validity) section. It is reported on the `condition` attribute.

```cs
/// <postcondition condition="result is whatever">result must not be null.</postcondition> // CSV2006: Postcondition 'result is whatever' is not a valid condition
```

```cs
/// <postcondition condition="Count == old -Count">The count is negated.</postcondition> // CSV2006: Postcondition 'Count == old -Count' is not a valid condition
```

Postconditions can use the `result` keyword for the return value and the `old` operator for a value on entry, as described in [Condition Validity](#condition-validity), and are treated slightly differently than preconditions, hence the separate diagnostic.

### CSV2007: `Description should end with a period`

This diagnostic is reported in any `<precondition>`, `<postcondition>` or `<invariant>` tag with a description that doesn't end with a period (U+002E). No other punctuation character is tolerated, nor child elements like `<see cref="…"/>`. Trailing whitespace, including line breaks and the `///` prefixes, is trimmed before the check. A description that is empty after trimming is not reported, since the description is optional. It is reported on the name of the tag in its start tag.

```cs
/// <precondition condition="x is not null" cref="System.ArgumentNullException">x must not be null</precondition> // CSV2007: Precondition description should end with a period
```

### CSV2008: `Malformed nothrow`

This diagnostic is reported in any `<nothrow>` tag that is malformed. A `<nothrow>` tag has no content, and no attribute other than `accessor`. The `accessor` attribute is allowed whatever the member and the value: [CSV2011](#csv2011-invalid-accessor) checks them. Only the first problem found in a tag is reported:
+ The first attribute of the tag other than `accessor`, in source order, is reported on that attribute.
+ Otherwise, if the tag has content, it is reported on the name of the tag in its start tag. Content is a child element, or text that is not whitespace once the `///` prefixes are removed: `<nothrow></nothrow>`, with nothing or only whitespace between the start tag and the end tag, is well-formed. The text of a CDATA section is text like any other. An XML comment or a processing instruction is not content: `<nothrow><!-- Checked by the tests. --></nothrow>` is well-formed.

```cs
/// <nothrow cref="System.IO.IOException"/> // CSV2008: Tag 'nothrow' has an unknown 'cref' attribute
/// <nothrow>The method does not throw.</nothrow> // CSV2008: Tag 'nothrow' must be empty
```

A malformed `<nothrow>` tag still declares that its code member does not throw: [CSV1005](#csv1005-method-declared-not-to-throw-may-throw), [CSV2009](#csv2009-duplicate-nothrow) and [CSV2010](#csv2010-nothrow-with-exception-tags) consider it like any other `<nothrow>` tag.

### CSV2009: `Duplicate nothrow`

This diagnostic is reported in each `<nothrow>` tag that applies to a code member already covered by a `<nothrow>` tag that precedes it, in source order. It is reported on the name of the tag in its start tag. For a property or an indexer, the tags are considered per accessor, as described in the [Contract Tags On Properties And Indexers](#contract-tags-on-properties-and-indexers) section: `<nothrow accessor="get"/>` and `<nothrow accessor="set"/>` together are valid, and equivalent to `<nothrow/>`. A tag is reported once, and when it duplicates several accessors, the message names the `get` accessor. A tag whose `accessor` attribute is reported by [CSV2011](#csv2011-invalid-accessor) covers no accessor: it is neither reported nor considered as a preceding tag.

```cs
/// <nothrow/>
/// <nothrow/> // CSV2009: Method 'Sum' has more than one 'nothrow' tag
```

```cs
/// <nothrow/>
/// <nothrow accessor="get"/> // CSV2009: Getter of property 'Count' has more than one 'nothrow' tag
```

### CSV2010: `Nothrow with exception tags`

This diagnostic is reported for each code member covered by at least one `<nothrow>` tag and at least one `<exception>` tag, in the first `<nothrow>` tag that covers it. A code member declared not to throw cannot throw the exceptions documented by `<exception>` tags, and the exceptions of its preconditions are documented by `<precondition>` tags. All `<exception>` tags count, including those for `ArgumentException` or a type derived from it, which [CSV1000](#csv1000-tag-exception-is-obsolete) reports as obsolete, for `Exception`, and those whose `cref` attribute the compiler could not resolve. It is reported on the name of the tag in its start tag.

For a property or an indexer, the tags are considered per accessor, as described in the [Contract Tags On Properties And Indexers](#contract-tags-on-properties-and-indexers) section: a tag without an `accessor` attribute covers every accessor. A `<nothrow>` tag is reported once, and when it conflicts for several accessors, the message names the `get` accessor. A tag whose `accessor` attribute is reported by [CSV2011](#csv2011-invalid-accessor) covers no accessor.

```cs
/// <exception cref="System.IO.IOException">The file cannot be read.</exception>
/// <nothrow/> // CSV2010: Tag 'nothrow' is not valid in method 'Read', which documents exceptions
```

```cs
/// <exception cref="System.IO.IOException" accessor="set">The file cannot be written.</exception>
/// <nothrow/> // CSV2010: Tag 'nothrow' is not valid in setter of property 'Content', which documents exceptions
```

### CSV2011: `Invalid accessor`

This diagnostic is reported on the `accessor` attribute of a `<precondition>`, `<postcondition>`, `<nothrow>` or `<exception>` tag when the attribute is not valid, as described in the [Contract Tags On Properties And Indexers](#contract-tags-on-properties-and-indexers) section. Only the first problem found is reported, in this order:
+ The tag documents something other than a property or an indexer. The message names the member or the type as in [CSV2000](#csv2000-contract-tag-not-supported-on-this-member).
+ The value of the attribute is not `get` or `set`, compared case-sensitively. An empty value is reported like any other.
+ The property or the indexer has no accessor of that kind: no `get` accessor for `get`, or neither a `set` nor an `init` accessor for `set`.

```cs
/// <nothrow accessor="get"/> // CSV2011: Attribute 'accessor' is not valid on method 'Read', only on properties and indexers
public static string Read(string path)
```

```cs
/// <nothrow accessor="Get"/> // CSV2011: Attribute 'accessor' has the value 'Get', which is neither 'get' nor 'set'
public int Count { get; set; }
```

```cs
/// <precondition condition="value >= 0" cref="System.ArgumentOutOfRangeException" accessor="set">The count must not be negative.</precondition> // CSV2011: Property 'Count' has no 'set' or 'init' accessor
public int Count { get; }
```

When [CSV2000](#csv2000-contract-tag-not-supported-on-this-member) is reported for a tag, this diagnostic is not reported for that tag.

When this diagnostic is reported for a tag of a property or an indexer, the tag applies to no accessor: the diagnostics that examine its code members, [CSV1005](#csv1005-method-declared-not-to-throw-may-throw), [CSV2003](#csv2003-invalid-exception-type), [CSV2004](#csv2004-invalid-condition-in-precondition), [CSV2006](#csv2006-invalid-condition-in-postcondition), [CSV2009](#csv2009-duplicate-nothrow) and [CSV2010](#csv2010-nothrow-with-exception-tags), ignore it. When it is reported for a tag of another member, the attribute is ignored, and the tag is checked as if it had no `accessor` attribute.

### CSV2012: `Invariant tag not supported on this member`

This diagnostic is reported in any `<invariant>` tag that documents something other than a class that is not static, or a structure, records included: a member, such as a method or a property, a static class, an interface, an enum, a delegate, a union or an extension block. It is reported on the name of the tag in its start tag. The message names the member or the type as in [CSV2000](#csv2000-contract-tag-not-supported-on-this-member), and a static class as `static class` followed by its name.

When this diagnostic is reported for a tag, no other diagnostic of this section is reported for that tag.

```cs
/// <invariant condition="Count >= 0">The count is not negative.</invariant> // CSV2012: Tag 'invariant' is not supported on method 'Read', only on classes and structures
public int Read()
```

```cs
/// <invariant condition="Version > 0">The version is positive.</invariant> // CSV2012: Tag 'invariant' is not supported on interface 'IContract', only on classes and structures
public interface IContract
```

### CSV2013: `Malformed invariant`

This diagnostic is reported in any `<invariant>` tag that is malformed, according to the [Malformed Contract Tags](#malformed-contract-tags) rules. The only required attribute is `condition`, and no other attribute is allowed, including `accessor`.

When this diagnostic is reported for a tag, [CSV2014](#csv2014-invalid-condition-in-invariant) and [CSV2015](#csv2015-invariant-reads-mutable-state) are not reported for that tag.

```cs
/// <invariant>The count is not negative.</invariant> // CSV2013: Invariant is missing the 'condition' attribute
/// <invariant condition="Count >= 0" cref="System.ArgumentException">The count is not negative.</invariant> // CSV2013: Invariant has an unknown 'cref' attribute
```

### CSV2014: `Invalid condition in invariant`

This diagnostic is reported for any `<invariant>` tag for which the `condition` attribute value is not a valid condition, according to the [Invariant Validity](#invariant-validity) section. It is reported on the `condition` attribute.

When this diagnostic is reported for a tag, [CSV2015](#csv2015-invariant-reads-mutable-state) is not reported for that tag.

```cs
/// <invariant condition="Count is whatever">The count is valid.</invariant> // CSV2014: Invariant 'Count is whatever' is not a valid condition
/// <invariant condition="result >= 0">The result is not negative.</invariant> // CSV2014: Invariant 'result >= 0' is not a valid condition
```

### CSV2015: `Invariant reads mutable state`

This diagnostic is reported for any `<invariant>` tag whose condition is valid, and uses, through `this`, explicitly or implicitly, a member that another assembly can change after the construction of the instance, or a static member that can change, as defined in the [Invariant Validity](#invariant-validity) section. It is reported on the `condition` attribute, once per tag, and the message names the first such member in source order.

```cs
public class Counter
{
    /// <summary>Gets the number of items counted.</summary>
    public int Count { get; set; }
}

/// <invariant condition="Count >= 0">The count is not negative.</invariant> // CSV2015: Invariant 'Count >= 0' reads property 'Count', which can change after construction
public class PositiveCounter : Counter
```

Invariants over such members are a future feature (see [Invariants Over Mutable State](#invariants-over-mutable-state)). Until then, an invariant can be stated with a property that cannot change, such as a get-only or `init` property, or that only the same assembly can change, with a `private` or `internal` `set` accessor.

### CSV2016: `Old value is the same as the current value`

This diagnostic is reported for each `old` operator in a `<postcondition>` tag whose condition is valid, according to the [Condition Validity](#condition-validity) section, when `old e` always has the same value as its operand `e`, so that `old` has no effect and is most likely a mistake. It is reported on the `condition` attribute, once per operator, in source order.

Let's call `M` the code member that the postcondition documents. `old e` has the same value as `e` when one of the following holds, checked in this order, and the message gives the first reason found:
1. `e` is a constant expression, such as `old 5`, `old (1 + 2)`, `old MaxCount` where `MaxCount` is a `const` field, or `old nameof(Count)`.
2. `e` is a parameter of `M` passed by value, possibly in parentheses, including the implicit `value` parameter of a `set` or `init` accessor, and the parameters of a primary constructor in its own postconditions. Such a parameter designates its value on entry in a postcondition, even if `M` assigns it, as described in [Parameters][result-spec-parameters] in the `result` keyword specification. A parameter passed with `in`, `ref readonly` or `ref` is not reported, since the variable it references can change during the call. A parameter of a primary constructor used in the postcondition of another member is not a parameter of `M`, and is not reported, since it can be assigned.
3. `e` is `this` in a class or a record class, possibly in parentheses, since the reference cannot change. `this` in a struct or a record struct is not reported: `old this` is then a copy of the value on entry.
4. `M` is an iterator, or an `async` iterator that returns `IAsyncEnumerable<T>` or `IAsyncEnumerator<T>`: its postconditions describe the state when the call returns, before its body runs, as described in [Iterators][result-spec-iterators] in the `result` keyword specification. For a property or an indexer, this applies to the postconditions that cover a `get` accessor that is an iterator: those with `accessor="get"`, and those without an `accessor` attribute when the `get` accessor is the only accessor. A method that returns a sequence without being an iterator, as in `return Items.Where(...)`, is not reported. For a partial method, or an accessor of a partial property or indexer, `M` is an iterator when its implementation part is, even if the tag is on the definition part, which has no body.

Only the operand as a whole is considered: `old p.Count`, where `p` is a parameter passed by value, and `old this.Count`, are not reported, since the object they read can change.

When a tag applies to several accessors, the operator is checked against each of them, the `get` accessor first, and is reported once, with the reason found for the first accessor that has one.

```cs
/// <postcondition condition="Count <= old MaxCount">The count does not exceed the maximum.</postcondition> // CSV2016: 'old MaxCount' in postcondition 'Count <= old MaxCount' is the same as 'MaxCount', which is a constant
/// <postcondition condition="Count == old count">The count is the given count.</postcondition> // CSV2016: 'old count' in postcondition 'Count == old count' is the same as 'count', which is a parameter passed by value
/// <postcondition condition="old this != null">The instance exists.</postcondition> // CSV2016: 'old this' in postcondition 'old this != null' is the same as 'this', which is 'this' in a class
/// <postcondition condition="Count == old Count">The count does not change.</postcondition> // CSV2016: 'old Count' in postcondition 'Count == old Count' is the same as 'Count', since the postconditions of an iterator describe the state when the call returns
```

In the messages, `old e` and `e` are written as in the `condition` attribute.

### Malformed Contract Tags

A `<precondition>`, `<postcondition>` or `<invariant>` tag is malformed if one of its required attributes is missing, or if it has an attribute that is not allowed. The required and allowed attributes are stated by [CSV2001](#csv2001-malformed-precondition) for `<precondition>`, by [CSV2005](#csv2005-malformed-postcondition) for `<postcondition>`, and by [CSV2013](#csv2013-malformed-invariant) for `<invariant>`.

Only the first problem found in a tag is reported:
+ The attributes of the tag are examined in source order, and the first one that is not allowed is reported.
+ Otherwise, the first missing attribute is reported, in the order `condition`, then `cref`.

A missing attribute is reported on the name of the tag in its start tag. An attribute that is not allowed is reported on that attribute.

An attribute that is present but empty is not missing: for example, an empty `condition` attribute, such as the one left by the [CSV1000](#csv1000-tag-exception-is-obsolete) code fix, is reported by [CSV2004](#csv2004-invalid-condition-in-precondition) in a precondition, or by [CSV2006](#csv2006-invalid-condition-in-postcondition) in a postcondition.

A duplicate attribute is not reported as malformed: the compiler already reports it as badly formed XML (CS1570) when `GenerateDocumentationFile` is set to `true`. Other diagnostics use the first occurrence of a duplicate attribute and ignore the others.

### Condition Validity

Let's call `M` the code member of the `<precondition>` or `<postcondition>` tag with the `condition` attribute to check, `expr` the string value of `condition`, and `C` the type that contains `M`. `M` is a method, an instance constructor, including a primary constructor, or an accessor of a property or an indexer. When the tag applies to several accessors, the condition is checked against each of them, and is valid only if it is valid for all of them. The diagnostic is reported once for the tag.

The parameters of an accessor are the parameters of its indexer, if any, and the implicit `value` parameter of a `set` or `init` accessor.

A condition is evaluated by the client of `M`, outside of `M`: before the call for a precondition, so that the client can verify it is true before calling `M`, and after the call for a postcondition. It must therefore be an expression that any client of `M` can execute, once each parameter of `M` is replaced by the corresponding argument, and each member of `C` used without qualification is replaced by a member access on the instance or type the client uses (`instance.Member` or `C.Member`).

To find the symbols that `expr` references, the analyzer binds `expr` as if it were written at the beginning of the body of `M`. This position is only a way to resolve names: the client uses the symbols found, not the text of `expr`, so the `using` directives of the client do not matter. Being inside `M` gives access to more than a client has, and rules 3 to 7 below remove that access.

The condition is valid if all of the following rules hold:
1. `expr` parses as a single expression. It is parsed by the compiler that runs the analyzer, so C#V extensions such as `implies` and `old` are accepted only with the C#V compiler. With another compiler, a condition that uses them is not checked, as described below. A postcondition is parsed as the C#V compiler parses the condition of a postcondition, where `result` and `old` are keywords. A precondition is parsed as regular code.
2. `expr` binds without error at the beginning of the body of `M`. If `M` has no body (abstract, interface, `extern` or partial declaration, auto-implemented accessor, or primary constructor), it is bound as if `M` had an empty body. The body of a constructor follows its constructor initializer, if any. In a postcondition, the `out` parameters of `M` and, if `M` is a constructor of a structure, the created structure are assigned.
3. Every member and every type that `expr` references is at least as accessible as `M`, taking the accessibility of containing types into account. The accessibility of an accessor is that of its own modifier, as in `private set`, or else that of its property or indexer. In addition:
   + A property or an indexer is referenced through the accessor that `expr` uses: `Count > 0` is not valid in a `public` method if `Count` is declared with `private get`.
   + The methods that a query expression calls, such as `Where`, are referenced members.
   + The value of an event, as in `Changed is not null`, has the accessibility of a `private` member of the type that declares the event, since C# lets only that type read it.
   + A type with the `file` modifier is accessible only in its file: `expr` can use it only if `M` is in a type that has the same modifier, or is accessible only in a type declared in a single file.
   + A parameter of the primary constructor of `C`, used in the condition of another member, has the accessibility of a `private` member of `C`.
   + An explicit interface implementation has the accessibility of the interface member it implements, restricted by the accessibility of `C`. A client that holds the interface must cast it to `C` to read the members of `C` that `expr` uses.
4. In a precondition, `expr` does not reference an `out` parameter of `M`, since it is not assigned when `M` is called.
5. `expr` does not use `base`, since a client cannot make a non-virtual call to a member of a base type.
6. `expr` accesses an instance member that is `protected`, `protected internal` or `private protected` only through `this`, explicitly or implicitly. A client of such a member is a derived type, which can access it only through an instance of its own type: replacing `this` with that instance is valid, but an access through any other expression, such as a parameter of type `C`, is not.
7. In a precondition of a constructor, `expr` does not use `this`, explicitly or implicitly, as in `Count` for `this.Count`, since the object does not exist when the client checks the precondition. Parameters, static members, such as `File.Exists(path)`, and the members of other instances, such as `other.Count` for a parameter `other` of type `C`, are allowed. A postcondition of a constructor can use `this` and the instance members of `C`, which describe the created object. The argument of the `nameof` operator does not use `this`: `nameof(Count)` is a constant, and the client can write it as `nameof(C.Count)`.
8. The type of `expr` is implicitly convertible to `bool`.
9. `expr` has no side effects in its syntax: it contains no assignment or compound assignment, no `++` or `--`, no `await`, no `out` or `ref` argument, no `throw` expression and no `stackalloc`. Calls to methods and properties are allowed, but whether they have side effects is not checked. The member initializers of an object initializer or a `with` expression, as in `new Size { Width = w }` or `p with { X = x }`, are not assignments, since they set the members of a new object. A nested initializer without `new`, as in `new Page { Lines = { item } }`, is an assignment, since it changes an object that the member already has.

As in any C# code, a lambda or a query in `expr` cannot use an instance member of a struct through `this`, nor a `ref`, `out` or `in` parameter. The value can be copied first with a pattern, as in `Min is int min && items.All(i => i > min)`.

When binding, names are resolved as they would be in the body of `M`:
+ Parameters of `M` take precedence over members of `C` with the same name.
+ Members of `C` include inherited members, and calls go through regular overload resolution, so methods, indexers, generic methods and extension methods can be used.
+ Type parameters of `M` and `C`, types of the namespace of `C` and its containing namespaces, and types imported by the `using` directives visible to `M` are available.
+ If `M` is static, instance members of `C` and `this` are not available.

Only errors make a condition invalid. Warnings, such as nullable warnings, are ignored, even if the project reports them as errors.

In a postcondition, `result` is a contextual keyword that represents the return value of `M`. Its type is the return type of `M` or, if that return type is `Task<T>` or `ValueTask<T>`, the type `T`. The return type of a `get` accessor is the type of its property or indexer. A constructor, and a `set` or `init` accessor, have no return value, as a method that returns `void`:
+ The keyword takes precedence over a parameter of `M` or a member of `C` called `result`, and over a variable called `result` declared in `expr`. To reference one of them, `expr` escapes the name as `@result`, which is an identifier bound with the rules above. This is how C# treats the `field` keyword in a property accessor.
+ Only a simple name where an expression is expected, and not followed by `::`, is the keyword, as in `result.Length`. `result` is an identifier when it is:
  + the name of a member access: `this.result`, `C.result` or `x?.result`;
  + the right part of a qualified name: `typeof(C.result)` or `global::result`;
  + the left part of an alias-qualified name: `result::C`;
  + in a position where a type is expected: `typeof(result)`, `default(result)`, `(result)x` or `x is result`;
  + the name of a named argument or of a property pattern, including the first name of an extended property pattern: `IsValid(result: 0)`, `x is { result: 0 }` or `x is { result.Length: 0 }`;
  + the name of a member of an anonymous type: `new { result = 0 }`;
  + the name of a declaration, as described below.
+ A variable declared in `expr`, such as a parameter of a lambda, a pattern variable or a range variable of a query expression, must be declared as `@result` if it is called `result`: `items.All(@result => result >= @result)`. A declaration of `result` without `@`, as in `x is int result`, makes the condition invalid. This is how C# treats a variable called `field` in a property accessor (CS9272).
+ If `M` returns `void`, `Task` or `ValueTask`, or has no return value, there is no return value and `result` makes the condition invalid, even if a parameter of `M` or a member of `C` is called `result`.
+ The return value has no name: in the argument of the `nameof` operator, the keyword makes the condition invalid, as `nameof(result)` or as the left part of a member access, as in `nameof(result.Length)`, even if a parameter of `M` or a member of `C` is called `result`. This is how C# treats `nameof(field)` and `nameof(field.Length)` in a property accessor. `nameof(@result)` follows the rules above. For the same reason, the keyword gives no name to a tuple element or to a member of an anonymous type: `(result, 1).result` and `new { result }` make the condition invalid, as `(field, 1).field` and `new { field }` do in C#. The element is read as `(result, 1).Item1`, and the member is named explicitly, as in `new { result = result }`. If `nameof` is a method in scope, it is an ordinary call and the keyword is the return value.

In a precondition, `result` is not a keyword, and `result` and `@result` are the same identifier.

In a postcondition, `old e` is the value of `e` on entry to `M`, as defined in the [`old` operator specification][old-spec]. Its type is the type of `e`. `old` is the keyword in the positions where `result` is, and `@old` is always an identifier: a parameter of `M`, a member of `C` or a variable called `old` is referenced as `@old`. `old e` binds as `e`, and the rules above apply to the whole condition, including the operand. In addition, the following make the condition invalid:
+ A syntax error, such as `old -x`, `old old x`, or `old` without an operand (rule 1). The operand is a primary expression: an operand that is a unary expression or a cast is written in parentheses, as in `old (-x)`.
+ `result` in the operand, as in `old result` or `old result.Length`, since the return value does not exist on entry, even if `result` is valid elsewhere in the condition.
+ `old e` as the argument of the `nameof` operator, as in `nameof(old Count)`, since `old e` has no name. If `nameof` is a method in scope, it is an ordinary call.
+ Another `old` operator in the operand, as in `old (old x)`.
+ An operand without a natural type, such as `null`, `default`, a collection expression, a target-typed `new()`, a lambda expression or a method group, even one with a natural delegate type, as in `old ((int x) => x)`.
+ An `out` parameter of `M` in the operand, since it is not assigned on entry.
+ A variable declared in `expr` outside the operand and used in the operand, such as a parameter of a lambda, a pattern variable or a range variable of a query expression, as in `items.All(i => old i.Value > 0)`, since it does not exist on entry. A variable declared in the operand itself is valid, as in `old Items.Count(i => i > 0)` or `old (x is int n ? n : 0)`.
+ A declaration of a variable called `old` without `@`, as in `x is int old`, as for `result`.

A valid `old e` that always has the same value as `e` is reported with [CSV2016](#csv2016-old-value-is-the-same-as-the-current-value).

In a precondition, `old` is not a keyword, and `old` and `@old` are the same identifier.

In an editor, the analyzer runs on the editor's own copy of Roslyn, and sees the `build_with_csharpv` property of a project built with the C#V compiler. `result` is still handled as described above, but this copy of Roslyn does not know the `implies` and `old` operators. When the compiler that runs the analyzer does not know an operator, a condition that uses it is not checked, and none of the diagnostics about the validity of conditions is reported for it:
+ For `implies`, this applies to the conditions of preconditions, postconditions and invariants that contain the identifier `implies`.
+ For `old`, this applies to the conditions of postconditions that contain the identifier `old`. The exception is a condition that declares a variable called `old` or `result` without `@`, such as `x is int old`: it is not valid with any compiler, and is reported with [CSV2006](#csv2006-invalid-condition-in-postcondition).

The escaped names `@implies` and `@old` don't count, but any other use of these names does, such as a parameter called `implies`, or a member called `old` in `p.old`. These conditions are checked during the build, where the C#V compiler runs the analyzer.

In Visual Studio, the verification in the background also checks them, since the CAWD compiler parses the code with the Roslyn of the C#V compiler, starting with its version 1.1.3. It checks the validity of conditions against the rules of this section, and reports a condition that is not valid as an unsupported feature, `CAWD6001`, located on its `condition` attribute. The analyzer reports it with [CSV3000](#csv3000-code-contract-error), as any other error of the verification, such as `CSV3000: CAWD6001: The condition value implies missing of the precondition tag of Sample.Check(bool) is not valid.`. An error in a condition that uses `implies` or `old` is therefore shown in the editor once the code has been verified, as long as the condition does not change. Without the verification in the background, such as in other editors, or until the verification ends, it is not reported in the editor.

The analyzer does not report these errors with [CSV2004](#csv2004-invalid-condition-in-precondition), [CSV2006](#csv2006-invalid-condition-in-postcondition) or [CSV2014](#csv2014-invalid-condition-in-invariant) instead (informative): the same error would be reported twice, once by each analyzer, and `CAWD6001` also covers other problems, such as a malformed tag or an invariant that reads mutable state, which have diagnostics of their own.

A condition is checked where it is written, against the code member `M` it documents. For a partial method, a partial constructor, or an accessor of a partial property or indexer, `M` is the part, definition or implementation, that has the tag. The `<inheritdoc>` tag is not resolved: a condition that a method could inherit is not checked against that method.

Implementation note (informative): with Roslyn, `expr` is parsed with `SyntaxFactory.ParseExpression`, which checks rule 1. A postcondition is parsed with parse options that have the feature `csharpv-postcondition`, and a precondition without it. With the C#V compiler, `result` is then a `ResultExpressionSyntax` node (kind 9500), and `old e` a `PrefixUnaryExpressionSyntax` of kind `OldExpression` (9502), whose operator token is an `OldKeyword` (8464). Roslyn ignores the feature. The analyzer is compiled against the official Roslyn packages, which don't have these names, and uses the numeric values. It cannot be bound with a speculative semantic model, such as one from `SemanticModel.TryGetSpeculativeSemanticModel`: a speculative model reports no binding error, and cannot bind in a method without a body. Instead, the analyzer binds the conditions in a copy of the syntax tree:
+ The body of each method `M` with conditions to check is replaced by one block per condition: `{ bool temp = expr; }` for a precondition, and `{ T ret = default!; bool temp = expr'; }` for a postcondition, where `T` is the type defined above, `temp` and `ret` are identifiers that don't collide with any name visible to `M`, and `expr'` is `expr` with each `result` keyword replaced by `ret`.
+ The analyzer checks whether the compiler that runs it knows `implies` and `old` with `SyntaxFacts.GetText`, which returns the text of the keywords `ImpliesKeyword` (8465) and `OldKeyword` (8464) only with the C#V compiler. The identifiers `implies` and `old` are searched in all the tokens of the parsed expression, including those that the parser skipped after a syntax error. The absence of a syntax error is not enough to check a condition: Roslyn parses `(a) implies (b)` as a cast, and `old (x)` as a call. Roslyn also parses `x is T ? old y : z` as a pattern that declares a variable `old` of type `T?`: since a pattern cannot have a nullable type, this is not considered a declaration of `old`.
+ The parsed expression is inserted in the copy as a syntax node, never as text: the copy is parsed as regular code, where `old e` does not parse.
+ With the C#V compiler, each `ResultExpressionSyntax` node is replaced by `ret`, and `@result` is an identifier. The compiler reports a `ResultExpressionSyntax` node left in a method body with CS0103.
+ Roslyn does not know the `result` keyword, and parses both `result` and `@result` as identifiers with the value text `result`. The analyzer tells them apart by the token text, which starts with `@` for the escaped form, and replaces only the unescaped simple names described above. The return value cannot be declared as a local called `result`, which would collide with a parameter of `M` called `result` (CS0136).
+ A declaration of `result` or `old` without `@` in a postcondition is found on the syntax of `expr`, before binding: the identifier of a lambda parameter, of a variable designation (pattern variable, `out var`, deconstruction), or of a query clause (`from`, `let`, `join`, `into`). The parser of the C#V compiler accepts these declarations.
+ `result` in the operand of `old`, and an `old` operator in the operand of another, are found on the syntax of `expr`, before `result` is replaced by `ret`: once replaced, `old ret.Length` would bind without error.
+ In the argument of `nameof`, the keyword is replaced by `(ret)` instead of `ret`, since `nameof(ret)` would give the name `ret`. The compiler then reports `nameof((ret))` as an expression that does not have a name (CS8081), and `nameof((ret).Length)` as a sub-expression in an argument to `nameof` (CS8082), as it does for `field`. If `nameof` is a method in scope, `nameof((ret))` is an ordinary call and nothing is reported.
+ When `M` returns `void`, `Task` or `ValueTask`, or has no return value, the declaration of `ret` is left out, but the keyword is still replaced: the compiler then reports `ret` as an undeclared name, an error of rule 2.
+ Diagnostics show the text of `expr` as written in the `condition` attribute, not `expr'`.
+ A method without a body is given one, and its `abstract` or `extern` modifier is removed. The body of a constructor is replaced in the same way, and its constructor initializer is kept.
+ The conditions of a primary constructor, and those of an accessor, are bound in a synthetic method added to `C`, whose body is made of the blocks above, since their code member cannot be given a body without changing `C`: an explicit constructor must chain to the primary constructor (CS8862), and an auto-implemented accessor with a body changes the property. The synthetic method has a name that does not collide with any name visible to `M`, and is static if the property or the indexer is static. It has the attributes of the property or the indexer, and its `unsafe` modifier if any, since they can change how `expr` binds. Its parameters are those of the primary constructor or of the accessor, including `value`, with the type of the property, for a `set` or `init` accessor. Its return type is the type of the property for a `get` accessor, and `void` otherwise. Its parameters hide the parameters of the primary constructor, as the parameters of `M` would. The rules are checked against `M`, not against the synthetic method.
+ The copy replaces the original tree in a new compilation, and is bound with its own semantic model. The errors reported in the declaration of `temp` are those of rules 2 and 8. Since the condition is at the beginning of the body, the compiler also reports a reference to an `out` parameter as unassigned (CS0269): this error is expected for rule 4 in a precondition, and ignored in a postcondition. The errors reported for a field of an `out` parameter (CS0170) and, before C# 11, for the structure that a constructor creates (CS0188), its auto-implemented properties (CS9014) and its fields (CS9015) are ignored in a postcondition too. These errors are not ignored when they concern a variable declared in `expr`, such as the pattern variable `p` in `other is Point p || p.X > 0`, where `Point` is a structure: `p` is not assigned where its pattern does not match, and the condition is invalid, as it is in C#. The variable is the one at the left of the member access the error is reported on: an error about a local is kept. The compiler reports no such error about another variable, since a range variable and a parameter that is not `out` are always assigned.
+ A warning that the options of the project promote to an error is recognized by the default severity of its descriptor. Promoting it doesn't make the condition invalid.
+ The C#V compiler binds `old e` as `e`, and exposes it as an `IUnaryOperation` of kind `UnaryOperatorKind.Old`, whose numeric value is `0x100`. It reports an operand without a natural type with CS8310, or with CS9176 for a collection expression, an error of rule 2.
+ Rules 3 to 7 are then checked on the symbols and operations of the bound expression, and rule 9 on its syntax. The symbols of the copy are never equal to those of the original compilation, so types are compared by their documentation comment ID. The rules of `old` that need symbols are checked on the bound expression: an `out` parameter used in the operand, and a local, a parameter or a range variable used in the operand whose declaration is in `expr` but outside the operand. CS0269 cannot be used for an `out` parameter in the operand: the compiler reports an unassigned variable only where it is first used, which can be outside the operand, as in `count == old count`. The compiler reports `nameof(old e)` with CS8081, an error of rule 2.
+ [CSV2016](#csv2016-old-value-is-the-same-as-the-current-value) is checked on the operations of the bound expression of a valid condition: the operand of each `IUnaryOperation` of kind `Old`, with its parentheses removed, has a constant value, is an `IParameterReferenceOperation` of a parameter passed by value of `M`, or of the synthetic method that stands for `M`, or is an `IInstanceReferenceOperation` of a class type. Whether `M` is an iterator is read from its symbol, or from the symbol of its implementation part for a partial definition.

The copy is built once per syntax tree, and only with the C#V compiler when the tree has well-formed conditions to check.

### Invariant Validity

Let's call `C` the type whose documentation comment contains the `<invariant>` tag, and `expr` the string value of its `condition` attribute. A client of `C` can rely on the invariant for any instance of `C`, and the verification checks it at the end of each constructor of `C`, and of each member that changes the state it reads, so `expr` is an expression evaluated on an instance of `C`, as if it were written in an instance method of `C`.

To find the symbols that `expr` references, the analyzer binds `expr` as if it were written at the beginning of the body of a parameterless instance method of `C` that returns `void`. The condition is valid if rules 1, 2, 5, 8 and 9 of the [Condition Validity](#condition-validity) section hold, with this method as `M`. The other rules don't apply: an invariant is a property of the instances of `C`, and can use members of any accessibility, including `private` members. Since the method returns `void`, `result` is not a keyword, and is an identifier like any other.

The condition reads only allowed state if every member that `expr` uses through `this`, explicitly or implicitly, including the members of the base types of `C`, is one of the following:
+ A `const` field, or a `readonly` field. The instance fields of a `readonly` structure are `readonly`.
+ A property that has no `set` accessor, and whose `get` accessor has no body: a get-only auto-property, or an auto-property with an `init` accessor, with or without a body. The properties generated for the positional parameters of a record are such properties. The `get` accessor of a partial property is that of its implementation.

  The property cannot be overridden: it is not `abstract`, and if it is `virtual` or `override`, it is `sealed` or `C` is `sealed`. A property of an interface is never in this case.
+ If `C` is a class, an instance field declared in `C`, or an auto-property declared in `C` that is neither `abstract`, `virtual` nor `override`, that no other assembly can change, as defined below. Such a member of a base class is not allowed, even if `C` can read it, since the members that change it keep the invariants of the base class, and not that of `C`.
+ A property or an instance method with a body, declared in the source of the project, in `C` or in one of its base classes, that cannot be overridden, as defined above, and doesn't implement a member of an interface. The body of its `get` accessor, or of the method, is an expression body or a single `return` statement, and every member that this body uses satisfies the rules of this list, with the same `C`. A member that uses itself, directly or indirectly, is accepted if its body uses no other member that is not.

and if every static member of `C` or of another type that `expr` uses is a `const` field, a `readonly` field, or a property of the same kind, or a member that is not a field or a property, such as a method. Otherwise [CSV2015](#csv2015-invariant-reads-mutable-state) is reported. In particular, a member that another assembly can change, such as a property of a `public` class with a `public` `set` accessor, a method whose body has several statements, an indexer, an event, and a parameter of a primary constructor that is not a record parameter, used through `this`, are reported, since C# allows a primary constructor parameter to be assigned.

No other assembly can change a field, or a property, if one of the following holds for the field, or for the `set` accessor of the property:
+ It is `private`, `private protected` or `internal`, or `C`, or a type that contains it, is.
+ It is `protected` or `protected internal`, and other assemblies can derive neither from `C` nor from a class of the assembly derived from it: each of these classes is `sealed`, is not accessible from other assemblies, or has only `private`, `private protected` and `internal` constructors.

If the assembly has an `InternalsVisibleTo` attribute that names an assembly that is not a test assembly, what is `internal` or `private protected` is accessible from another assembly, and these rules only accept what is `private`, or contained in a `private` type. A test assembly is an assembly whose name, without the public key that can follow it in the attribute, ends with `.Test`, `.Tests`, `.UnitTests` or `.IntegrationTests`, ignoring case. The code of a test assembly is not checked, and is trusted to keep the invariant: it is not part of the product, so a test that breaks an invariant doesn't change what is proved of the product. The name is used because the attribute gives nothing else: the properties of the other project, such as `IsTestProject`, are not known when the assembly is compiled.

A `set` accessor that implements an accessor of an interface, in `C` or in a derived class, can always be written from other assemblies, since it can be called through the interface.

The verification of another assembly would not report a change that breaks the invariant, since the contract catalog doesn't represent invariants.

A member is used through `this` even if `expr` doesn't name it on `this`:
+ An instance method converted to a delegate, as in `Items.All(IsValid)`, is used as if it were called.
+ A member in a property pattern matched with `this`, as in `this is { Count: > 0 }` or `this switch { { Count: > 0 } => true, _ => false }`.
+ A positional pattern matched with `this` uses the `Deconstruct` method of `C`. The one that the compiler generates for a record is accepted if the properties it reads are.
+ A list pattern matched with `this`, and an index or a range applied to `this`, use an indexer.

The argument of the `nameof` operator is not examined, since it is a constant.

The members of other values, such as `IsDefault` in `Namespaces.IsDefault`, or `Count` in `Items.Count`, are not examined by the analyzer: whether they read state that can change depends on their type. The translation to Dafny checks them, and doesn't support an invariant that reads mutable state through them.

Implementation note (informative): the condition is bound as specified in the implementation note of the [Condition Validity](#condition-validity) section, in a synthetic instance method added to `C`, whose body is the block `{ bool temp = expr; }`.

## Code Contract Diagnostics

### Verification In The Background

The code contracts of a project are verified in the background by the CAWD toolchain, while the user edits the code. The analyzer uses the CAWD analyzer library, specified in [this document][cawd-analyzer-spec], which sends the code to the CAWD compiler, keeps the errors it returns, and follows their location when the code changes. The analyzer decides nothing about the verification itself, such as when it starts. It only:
+ Calls `CawdAnalyzer.OpenCawdAnalyzer` from a compilation start action, with the compilation and the options of the context.
+ Calls the `GetVerificationResults` method of the returned object from a semantic model action, with the syntax tree of the semantic model, and reports a diagnostic for each error it returns ([CSV3000](#csv3000-code-contract-error)). A semantic model action is a per-file action, so the diagnostics are refreshed during background analysis in the IDE, not only during a build or full solution analysis.

A project enables the verification by referencing the `C-Sharp-V.Verification` package, version 1.1.0 or later, the first one that makes all the properties read by the library visible to Roslyn. If the project doesn't reference this package, the library does nothing and nothing is reported.

The analyzer package contains a `.props` file in its `build` folder, imported by MSBuild in the projects that reference the package. Since NuGet imports only a file named after the package, its name is the ID of the package: `C-Sharp-V.Analyzer.props`, or `C-Sharp-V.Analyzer-Debug.props` in the debug package. It declares the `CawdAddTriggerFile` target, which adds the trigger file as an `AdditionalFiles` item in design-time builds of Visual Studio, as specified in the [Trigger File][cawd-analyzer-trigger-spec] section of the CAWD analyzer specification. The CAWD compiler writes this file when a verification ends, so that Roslyn runs the analyzer again. The content of the file is never read. There is no trigger file during a build, so the analyzer does no verification and CSV3000 is not reported: the CAWD builder verifies the code during a build.

The verification in the background is disabled:
+ By setting the `CawdBackgroundVerify` property to `false` in the project.
+ By setting the severity of CSV3000 to `none` for the whole project, since Roslyn doesn't run an analyzer whose diagnostics are all disabled. For this reason, the analyzer class that reports CSV3000 reports no other diagnostic.

Known limitation: an analyzer installed as a Visual Studio extension, rather than with the analyzer package, comes with no `.props` file. A project that doesn't reference the analyzer package has no trigger file, so there is no verification.

### CSV3000: `Code contract error`

This diagnostic is reported for each error returned by the verification in the background, such as a contract that could not be proved, or a feature that the verification doesn't support. It runs on all compilers, since the verification doesn't depend on the compiler that builds the project.

+ The location and the additional locations are those of the error (`Location` and `AdditionalLocations`).
+ The message is the identifier of the error, followed by a colon, a space and its message (`Id` and `Message`). The message of the error is written by the CAWD toolchain in English, and is not translated. The title of the diagnostic is translated.
+ The severity is that of the descriptor, `Warning` by default, or the one the project sets for CSV3000, whether the error is an error or a warning for the verification (`Severity`). The severity cannot be set for a single identifier such as `CAWD9001`.
+ Errors in generated code are reported, unlike the other diagnostics of the analyzer, as the CAWD builder does during a build.

```
warning CSV3000: CAWD9001: A postcondition might not hold. Related: This is the postcondition.
```

## Style Diagnostics

These diagnostics check how a documentation comment is laid out. They report nothing about what the comment states. Their identifiers start at CSV2100.

### CSV2100: `Contract tags out of order`

This diagnostic checks the order of the tags that state the contract of a member in its documentation comment. These tags fall in three groups:
+ `precondition`: the `<precondition>` tags.
+ `exception`: the `<exception>` and `<nothrow>` tags. A code member is covered by either one or the other ([CSV2010](#csv2010-nothrow-with-exception-tags)), so they share a group. A property or an indexer can have both, for different accessors, and they stay in the same group.
+ `postcondition`: the `<postcondition>` tags.

The order of the groups is read from the `csharpv_contract_tag_order` option of the `.editorconfig` file that applies to the syntax tree, through `AnalyzerConfigOptionsProvider.GetOptions`. Its value is the list of the three group names, separated by commas, each one exactly once. Whitespace around a name is ignored, and names are compared case-insensitively. The default order, used when the option is missing or its value is not valid, is:

```ini
csharpv_contract_tag_order = precondition, exception, postcondition
```

The tags of the three groups are examined in source order, and other tags are ignored. The diagnostic is reported on the first tag whose group comes before the group of a tag that precedes it, on the name of the tag in its start tag. It is reported at most once per documentation comment, as defined in the [New Tags](#new-tags) section: if the comment is made of several pieces, their tags are ordered together. Its message names this tag and the first tag that precedes it with a group that comes later.

```cs
/// <summary>Reads records.</summary>
/// <postcondition condition="result >= 0">The result is not negative.</postcondition>
/// <precondition condition="count >= 0" cref="System.ArgumentOutOfRangeException">The count must not be negative.</precondition> // CSV2100: Tag 'precondition' should be placed before tag 'postcondition'
public static int ReadRecords(int count)
```

The diagnostic applies to the documentation comment of any member or type, including those where a tag is not supported, such as a `<precondition>` tag on a constructor, which is reported by [CSV2000](#csv2000-contract-tag-not-supported-on-this-member). Malformed tags are ordered like the other tags of their group.

A code fix reorders the tags of the three groups in the documentation comment. The places that these tags occupy in the comment stay the same, and are filled with the same tags sorted by group, in the configured order. Within a group, the tags keep their relative order. Other tags, such as `<summary>`, `<param>` or `<returns>`, do not move. A tag moves with the lines it occupies, including the `///` prefixes. The code fix is not offered if one of these tags shares a line with another tag or with text, including the delimiters of a `/** */` comment, or has no end tag, since it then extends to the end of the comment. It is not offered either if the tags are in several pieces of the documentation comment.

## Features That Will Be Added In The Future

### Suggesting The `<nothrow>` Tag

A future diagnostic, with no identifier assigned yet, will suggest adding a `<nothrow>` tag. It is postponed until the analyzer can use the flow analysis of the [Code Contract Diagnostics](#code-contract-diagnostics): without it, most methods cannot be proven not to throw. For example, an array element access such as `buffer[index]` can throw `IndexOutOfRangeException` unless the analysis proves that `index` is within the bounds of the array. The rules below are a draft, written before that analysis was available.

The diagnostic suggests adding a `<nothrow>` tag to a method that can be proven to throw no exception other than those of its preconditions. It is an information: a method that cannot be proven not to throw is not reported, and with the current contract catalog, most methods that call members of other assemblies are not. It is reported more often as contracts cover more members.

It applies to a method that:
+ Has at least one documentation tag, as for [CSV1001](#csv1001-method-may-throw-undocumented-exception).
+ Has no `<nothrow>`, `<exception>` or `<inheritdoc>` tag.
+ Has a body. For a partial method, the code is the code of its implementation.
+ Is not an `async` method or an iterator, since the exceptions of their code are not thrown by the call but stored in the task or thrown during the enumeration.

The method can be proven not to throw if every element of its code that can throw an exception is proven not to throw, or throws an exception that cannot escape the method, according to the [Exception Escape](#exception-escape) rules. An element that can throw an exception of an unknown type is examined with these rules as if it threw `Exception`: only a `catch` clause that catches `Exception` stops it. The elements are:
+ The `throw` statements and expressions, as examined by [CSV1005](#csv1005-method-declared-not-to-throw-may-throw), with the same exceptions ignored: a `throw` of `ArgumentException` or a type derived from it does not prevent reporting the diagnostic, so that a method that only checks its arguments can be declared not to throw.
+ The elements that can throw listed in [CSV1002](#csv1002-method-is-documenting-an-exception-it-cannot-throw), except the access to a static member of the type that contains the method, or of one of its base types, which are already initialized when the method runs.
+ Pointer operations in unsafe code, which [CSV1002](#csv1002-method-is-documenting-an-exception-it-cannot-throw) treats as not throwing, can throw here. They prevent reporting the diagnostic.
+ The calls, as defined in [CSV1002](#csv1002-method-is-documenting-an-exception-it-cannot-throw). A call is proven not to throw if it is a call to:
  * A member of a referenced assembly whose effective contract, obtained from the contract catalog as in the [Effective Contracts](#effective-contracts) section, has its `ThrowBehavior` member set to `ThrowBehavior.NoThrow`.
  * A member of the compilation that has a `<nothrow>` tag and no `<exception>` tag.
  * A `private` member of the compilation without a `<nothrow>` tag, a local function or a lambda, that is proven not to throw with the rules of this section, recursively. Such a member that is an `async` method or an iterator is not proven not to throw. The rest of the documentation of such a member does not matter. As in [CSV1002](#csv1002-method-is-documenting-an-exception-it-cannot-throw), any member already encountered is treated as not throwing. Unlike [CSV1002](#csv1002-method-is-documenting-an-exception-it-cannot-throw), a member at the depth limit of 64 is treated as throwing, since nothing is proven about it.
  * A delegate or function pointer invocation, and a call to any other member, are not proven not to throw.
+ The dereferences of a null reference (`NullReferenceException`), described below.

The preconditions of a called member are assumed to be met: the exceptions they throw are not considered. Checking that a caller meets the preconditions of the members it calls is the role of the code contract checks (see [CSV3000](#csv3000-code-contract-error)). Likewise, a virtual or interface member is assumed to be implemented according to its contract.

A dereference is any operation for which the compiler would report a dereference of a possibly null reference (CS8602) if the expression could be null, such as a member access, an element access, or an invocation of an instance member on an expression of a reference type. The analyzer uses the null-state that the compiler computes for the dereferenced expression, with the following changes:
+ Where the nullable analysis is disabled, any expression of a reference type may be null.
+ An expression with the null-forgiving operator `!` may be null.
+ A parameter of a reference type of the analyzed method may be null, unless the method has a precondition whose condition is `p is not null` or `p != null`, where `p` is the parameter, or whose condition is a `&&` operation with one of these as an operand, at any depth. The nullable annotation of the parameter is not enough: a caller can pass `null` anyway. In a member analyzed recursively, the nullable annotations of the parameters are trusted, since all its callers are in the compilation, where the compiler checks their arguments.

The diagnostic is reported on the name of the method in its declaration. Its message names the method.

```cs
/// <summary>Computes the sum of two values.</summary>
public static int Sum(int a, int b) => a + b; // Method 'Sum' does not throw, consider adding a <nothrow/> tag
```

### Invariants Over Mutable State

In this version, the condition of an `<invariant>` tag reads only state that doesn't change after construction, or that only the same assembly can change ([CSV2015](#csv2015-invariant-reads-mutable-state)). The verification cannot prove an invariant over other mutable state yet, such as the content of a list, or a property that another assembly can set: after a call, it knows nothing of the state that the call may have modified, which, in this version, is any object. A future version will support such invariants once the code contracts state which objects a method may modify, and which objects an instance owns. The CAWD translation library specification describes this path in its Future Features section.

[adpt-pattern-spec]: https://github.com/C-Sharp-V/AdptPattern/blob/master/Doc/ADPT-PatternLibrary-Specifications.md
[cawd-analyzer-spec]: https://github.com/C-Sharp-V/CawdAnalyzer/blob/master/Doc/CSharpV-CAWD-Analyzer-Specifications.md
[cawd-analyzer-trigger-spec]: https://github.com/C-Sharp-V/CawdAnalyzer/blob/master/Doc/CSharpV-CAWD-Analyzer-Specifications.md#trigger-file
[data-model-spec]: https://github.com/C-Sharp-V/DataModel/blob/master/Doc/DataModel-Specification.md
[contract-catalog-spec]: https://github.com/C-Sharp-V/contractCatalog/blob/master/Doc/ContractCatalog-Specification.md
[csharp-definition-annex-d]: https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/language-specification/documentation-comments
[old-spec]: https://github.com/C-Sharp-V/roslyn/blob/csharpv/main/C-Sharp-V/Doc/OldOperator-Specification.md
[result-spec-parameters]: https://github.com/C-Sharp-V/roslyn/blob/csharpv/main/C-Sharp-V/Doc/ResultKeyword-Specification.md#parameters
[result-spec-iterators]: https://github.com/C-Sharp-V/roslyn/blob/csharpv/main/C-Sharp-V/Doc/ResultKeyword-Specification.md#iterators
