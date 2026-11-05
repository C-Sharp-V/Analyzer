extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class DuplicateNoThrowTests
{
    private const string Id = "CSV2009";

    [Test]
    public async Task TestReportsSecondTag()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <summary>Computes the sum of two values.</summary>
                /// <nothrow/>
                /// <{|#0:nothrow|}/>
                public static int Sum(int a, int b) => a + b;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Sum' has more than one 'nothrow' tag")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsEveryTagAfterTheFirst()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <nothrow/>
                /// <summary>Computes the sum of two values.</summary>
                /// <{|#0:nothrow|}></nothrow>
                /// <{|#1:nothrow|}/>
                public static int Sum(int a, int b) => a + b;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Sum' has more than one 'nothrow' tag"),
            AnalyzerVerifier.Diagnostic(Id, 1, "Method 'Sum' has more than one 'nothrow' tag")).ConfigureAwait(false);
    }

    // A malformed tag still counts, and is reported by both diagnostics.
    [Test]
    public async Task TestReportsMalformedDuplicate()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <nothrow {|#0:reason="none"|}/>
                /// <{|#1:nothrow|}>The method does not throw.</nothrow>
                public static int Sum(int a, int b) => a + b;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV2008", 0, "Tag 'nothrow' has an unknown 'reason' attribute"),
            AnalyzerVerifier.Diagnostic("CSV2008", 1, "Tag 'nothrow' must be empty"),
            AnalyzerVerifier.Diagnostic(Id, 1, "Method 'Sum' has more than one 'nothrow' tag")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsTagsInSeparateComments()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /** <nothrow/> */
                /// <{|#0:nothrow|}/>
                public static int Sum(int a, int b) => a + b;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Sum' has more than one 'nothrow' tag")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresPrefixedTag()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <nothrow/>
                /// <x:nothrow/>
                public static int Sum(int a, int b) => a + b;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresSingleTag()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <summary>Computes the sum of two values.</summary>
                /// <nothrow/>
                public static int Sum(int a, int b) => a + b;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsDuplicateInConstructor()
    {
        const string Source = """
            namespace Sample;

            public class Reader
            {
                /// <nothrow/>
                /// <{|#0:nothrow|}/>
                public Reader()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Constructor 'Reader' has more than one 'nothrow' tag")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsDuplicateInPrimaryConstructor()
    {
        const string Source = """
            namespace Sample;

            /// <nothrow/>
            /// <{|#0:nothrow|}/>
            public record Reader(string Path);
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Constructor 'Reader' has more than one 'nothrow' tag")).ConfigureAwait(false);
    }

    [TestCase("<nothrow/>", "<{|#0:nothrow|} accessor=\"get\"/>", "Getter of property 'Count'")]
    [TestCase("<nothrow/>", "<{|#0:nothrow|} accessor=\"set\"/>", "Setter of property 'Count'")]
    [TestCase("<nothrow accessor=\"get\"/>", "<{|#0:nothrow|}/>", "Getter of property 'Count'")]
    [TestCase("<nothrow accessor=\"set\"/>", "<{|#0:nothrow|} accessor=\"set\"/>", "Setter of property 'Count'")]
    public async Task TestReportsDuplicateInAccessor(string first, string second, string name)
    {
        string Source = $$"""
            namespace Sample;

            public class Reader
            {
                /// {{first}}
                /// {{second}}
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"{name} has more than one 'nothrow' tag")).ConfigureAwait(false);
    }

    // A tag that duplicates several accessors is reported once, naming the get accessor.
    [TestCase("public int Count { get; init; }", "Getter of property 'Count'")]
    [TestCase("public int this[int index] { get => index; set { } }", "Getter of indexer 'this[int]'")]
    public async Task TestNamesGetterInMessage(string member, string name)
    {
        string Source = $$"""
            namespace Sample;

            public class Reader
            {
                /// <nothrow accessor="set"/>
                /// <nothrow accessor="get"/>
                /// <{|#0:nothrow|}/>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"{name} has more than one 'nothrow' tag")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestNamesInitAccessorInMessage()
    {
        const string Source = """
            namespace Sample;

            public class Reader
            {
                /// <nothrow accessor="set"/>
                /// <{|#0:nothrow|}/>
                public int Count { get; init; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Init accessor of property 'Count' has more than one 'nothrow' tag")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresTagsForDifferentAccessors()
    {
        const string Source = """
            namespace Sample;

            public class Reader
            {
                /// <nothrow accessor="get"/>
                /// <nothrow accessor="set"/>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // A tag whose accessor attribute is reported by CSV2011 covers no accessor, and is neither reported nor considered as a preceding tag.
    [Test]
    public async Task TestIgnoresTagWithInvalidAccessor()
    {
        const string Source = """
            namespace Sample;

            public class Reader
            {
                /// <nothrow {|#0:accessor="Get"|}/>
                /// <nothrow/>
                /// <nothrow {|#1:accessor="set"|}/>
                public int Count { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV2011", 0, "Attribute 'accessor' has the value 'Get', which is neither 'get' nor 'set'"),
            AnalyzerVerifier.Diagnostic("CSV2011", 1, "Property 'Count' has no 'set' or 'init' accessor")).ConfigureAwait(false);
    }
}
