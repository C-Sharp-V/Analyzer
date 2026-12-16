extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class InvalidAccessorTests
{
    private const string Id = "CSV2011";

    [TestCase("""<nothrow {|#0:accessor="get"|}/>""", "public static void Read() { }", "method 'Read'")]
    [TestCase("""<precondition condition="true" cref="System.ArgumentException" {|#0:accessor="set"|}>The arguments are valid.</precondition>""", "public Reader(int count) { }", "constructor 'Reader'")]
    [TestCase("""<postcondition condition="true" {|#0:accessor="get"|}>The reader is valid.</postcondition>""", "public Reader() { }", "constructor 'Reader'")]
    [TestCase("""<exception cref="System.IO.IOException" {|#0:accessor="get"|}>The file cannot be read.</exception>""", "public static void Read() { }", "method 'Read'")]
    public async Task TestReportsAttributeOnSupportedMember(string tag, string member, string name)
    {
        string Source = $$"""
            namespace Sample;

            public class Reader
            {
                /// {{tag}}
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Attribute 'accessor' is not valid on {name}, only on properties and indexers")).ConfigureAwait(false);
    }

    [TestCase("class Reader(int count)", "class 'Reader'")]
    [TestCase("record Reader(int Count)", "record 'Reader'")]
    public async Task TestReportsAttributeOnPrimaryConstructor(string declaration, string name)
    {
        string Source = $$"""
            namespace Sample;

            /// <nothrow {|#0:accessor="get"|}/>
            public {{declaration}};
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Attribute 'accessor' is not valid on {name}, only on properties and indexers")).ConfigureAwait(false);
    }

    // An <exception> tag is not reported by CSV2000, so its attribute is checked on any member.
    [TestCase("public int Count;", "field 'Count'")]
    [TestCase("static Reader() { }", "static constructor 'Reader'")]
    [TestCase("public class Inner { }", "class 'Inner'")]
    public async Task TestReportsAttributeOfExceptionOnUnsupportedMember(string member, string name)
    {
        string Source = $$"""
            namespace Sample;

            public class Reader
            {
                /// <exception cref="System.IO.IOException" {|#0:accessor="get"|}>The file cannot be read.</exception>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Attribute 'accessor' is not valid on {name}, only on properties and indexers")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresExceptionWithoutAttributeOnUnsupportedMember()
    {
        const string Source = """
            namespace Sample;

            public class Reader
            {
                /// <exception cref="System.IO.IOException">The file cannot be read.</exception>
                public int Count;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // When CSV2000 is reported for a tag, its attribute is not checked.
    [Test]
    public async Task TestIgnoresContractTagOnUnsupportedMember()
    {
        const string Source = """
            namespace Sample;

            public class Reader
            {
                /// <{|#0:nothrow|} accessor="get"/>
                public int Count;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV2000", 0, "Tag 'nothrow' is not supported on field 'Count', only on methods, constructors, properties and indexers")).ConfigureAwait(false);
    }

    [TestCase("Get")]
    [TestCase("init")]
    [TestCase("get set")]
    [TestCase(" get")]
    public async Task TestReportsInvalidValue(string value)
    {
        string Source = $$"""
            namespace Sample;

            public class Reader
            {
                /// <nothrow {|#0:accessor="{{value}}"|}/>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Attribute 'accessor' has the value '{value}', which is neither 'get' nor 'set'")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsEmptyValue()
    {
        const string Source = """
            namespace Sample;

            public class Reader
            {
                /// <exception cref="System.IO.IOException" {|#0:accessor=""|}>The file cannot be read.</exception>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Attribute 'accessor' has the value '', which is neither 'get' nor 'set'")).ConfigureAwait(false);
    }

    [TestCase("public int Count { set { } }", "get", "Property 'Count' has no 'get' accessor")]
    [TestCase("public int Count { get; }", "set", "Property 'Count' has no 'set' or 'init' accessor")]
    [TestCase("public int Count => 0;", "set", "Property 'Count' has no 'set' or 'init' accessor")]
    [TestCase("public int this[int index] { set { } }", "get", "Indexer 'this[int]' has no 'get' accessor")]
    [TestCase("public int this[string key, int index] => index;", "set", "Indexer 'this[string, int]' has no 'set' or 'init' accessor")]
    public async Task TestReportsMissingAccessor(string member, string accessor, string message)
    {
        string Source = $$"""
            namespace Sample;

            public class Reader
            {
                /// <postcondition condition="true" {|#0:accessor="{{accessor}}"|}>The reader is valid.</postcondition>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, message)).ConfigureAwait(false);
    }

    // The exception type and the condition of a tag that applies to no accessor are not checked, even if the condition cannot be parsed.
    [TestCase("value is whatever")]
    [TestCase("value &gt;")]
    public async Task TestReportsOnlyMissingAccessor(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public class Reader
            {
                /// <precondition condition="{{condition}}" cref="System.Exception" {|#0:accessor="set"|}>The value is valid.</precondition>
                public int Count { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Property 'Count' has no 'set' or 'init' accessor")).ConfigureAwait(false);
    }

    [TestCase("public int Count { get; set; }", "get")]
    [TestCase("public int Count { get; set; }", "set")]
    [TestCase("public int Count { get; init; }", "set")]
    [TestCase("public int Count { private get; set; }", "get")]
    [TestCase("public int this[int index] { get => index; set { } }", "set")]
    [TestCase("public int Count { get; set; }", "&#103;et", TestName = "{m}(CharacterReferenceInGet)")]
    public async Task TestIgnoresValidAttribute(string member, string accessor)
    {
        string Source = $$"""
            namespace Sample;

            public class Reader
            {
                /// <precondition condition="true" cref="System.ArgumentException" accessor="{{accessor}}">The arguments are valid.</precondition>
                /// <postcondition condition="true" accessor="{{accessor}}">The reader is valid.</postcondition>
                /// <exception cref="System.IO.IOException" accessor="{{accessor}}">The file cannot be read.</exception>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    // An attribute with a prefix is not the accessor attribute.
    [Test]
    public async Task TestIgnoresPrefixedAttribute()
    {
        const string Source = """
            namespace Sample;

            public class Reader
            {
                /// <exception cref="System.IO.IOException" x:accessor="Get">The file cannot be read.</exception>
                public static void Read() { }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // A tag whose attribute is not valid applies to no accessor: its condition and its exception type are not checked.
    [Test]
    public async Task TestIgnoresTagWithInvalidAttribute()
    {
        const string Source = """
            namespace Sample;

            internal sealed class InvalidCountException : System.ArgumentException
            {
            }

            public class Reader
            {
                /// <precondition condition="x is whatever" cref="InvalidCountException" {|#0:accessor="Set"|}>The count must not be negative.</precondition>
                /// <postcondition condition="x is whatever" {|#1:accessor="set"|}>The count is not negative.</postcondition>
                public int Count { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Attribute 'accessor' has the value 'Set', which is neither 'get' nor 'set'"),
            AnalyzerVerifier.Diagnostic(Id, 1, "Property 'Count' has no 'set' or 'init' accessor")).ConfigureAwait(false);
    }

    // A tag whose attribute is not valid still has a type that must be a type (CSV2002), but is not checked further (CSV2003).
    [Test]
    public async Task TestReportsExceptionThatIsNotTypeWithInvalidAttribute()
    {
        const string Source = """
            namespace Sample;

            public class Reader
            {
                /// <precondition condition="true" {|#0:cref="string.IsNullOrEmpty"|} {|#1:accessor="Get"|}>The arguments are valid.</precondition>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV2002", 0, "Precondition exception 'string.IsNullOrEmpty' does not resolve to a type"),
            AnalyzerVerifier.Diagnostic(Id, 1, "Attribute 'accessor' has the value 'Get', which is neither 'get' nor 'set'")).ConfigureAwait(false);
    }

    // On a member other than a property or an indexer, the attribute is ignored, and the tag is checked as if it had none.
    [Test]
    public async Task TestChecksTagWithIgnoredAttribute()
    {
        const string Source = """
            namespace Sample;

            public static class Reader
            {
                /// <precondition {|#0:condition="x is whatever"|} cref="System.ArgumentException" {|#1:accessor="get"|}>The arguments are valid.</precondition>
                public static void Read(int x) { }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic("CSV2004", 0, "Precondition 'x is whatever' is not a valid condition"),
            AnalyzerVerifier.Diagnostic(Id, 1, "Attribute 'accessor' is not valid on method 'Read', only on properties and indexers")).ConfigureAwait(false);
    }
}
