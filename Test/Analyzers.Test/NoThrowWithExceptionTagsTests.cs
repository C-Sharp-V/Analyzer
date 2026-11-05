extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class NoThrowWithExceptionTagsTests
{
    private const string Id = "CSV2010";

    [TestCase("<exception cref=\"System.IO.IOException\">The file cannot be read.</exception>")]
    [TestCase("<exception cref=\"System.ArgumentNullException\">The path is null.</exception>")]
    [TestCase("<exception cref=\"System.Exception\">Something failed.</exception>")]
    [TestCase("<exception>The file cannot be read.</exception>")]
    [TestCase("<exception/>")]
    public async Task TestReportsNoThrowWithExceptionTag(string exceptionTag)
    {
        string Source = $$"""
            namespace Sample;

            public static class Files
            {
                /// {{exceptionTag}}
                /// <{|#0:nothrow|}/>
                public static string Read(string path) => path;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'nothrow' is not valid in method 'Read', which documents exceptions")).ConfigureAwait(false);
    }

    // A cref that the compiler cannot resolve (CS1574) still makes an exception tag.
    [Test]
    public async Task TestReportsNoThrowWithUnresolvedExceptionTag()
    {
        const string Source = """
            namespace Sample;

            public static class Files
            {
                /// <exception cref="MissingException">The file cannot be read.</exception>
                /// <{|#0:nothrow|}/>
                public static string Read(string path) => path;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'nothrow' is not valid in method 'Read', which documents exceptions")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsNoThrowBeforeExceptionTags()
    {
        const string Source = """
            namespace Sample;

            public static class Files
            {
                /// <{|#0:nothrow|}/>
                /// <exception cref="System.IO.IOException">The file cannot be read.</exception>
                /// <exception cref="System.UnauthorizedAccessException">The file cannot be accessed.</exception>
                public static string Read(string path) => path;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'nothrow' is not valid in method 'Read', which documents exceptions")).ConfigureAwait(false);
    }

    // Only the first nothrow tag is reported, the following ones are duplicates.
    [Test]
    public async Task TestReportsFirstNoThrowOnly()
    {
        const string Source = """
            namespace Sample;

            public static class Files
            {
                /// <exception cref="System.IO.IOException">The file cannot be read.</exception>
                /// <{|#0:nothrow|}/>
                /// <{|#1:nothrow|}/>
                public static string Read(string path) => path;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'nothrow' is not valid in method 'Read', which documents exceptions"),
            AnalyzerVerifier.Diagnostic("CSV2009", 1, "Method 'Read' has more than one 'nothrow' tag")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsMalformedNoThrow()
    {
        const string Source = """
            namespace Sample;

            public static class Files
            {
                /// <exception cref="System.IO.IOException">The file cannot be read.</exception>
                /// <{|#0:nothrow|}>The method does not throw.</nothrow>
                public static string Read(string path) => path;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV2008", 0, "Tag 'nothrow' must be empty"),
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'nothrow' is not valid in method 'Read', which documents exceptions")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresPrefixedExceptionTag()
    {
        const string Source = """
            namespace Sample;

            public static class Files
            {
                /// <x:exception cref="System.IO.IOException">The file cannot be read.</x:exception>
                /// <nothrow/>
                public static string Read(string path) => path;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresNoThrowWithPrecondition()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <precondition condition="values is not null" cref="System.ArgumentNullException">The values are required.</precondition>
                /// <nothrow/>
                public static int Count(int[] values)
                {
                    System.ArgumentNullException.ThrowIfNull(values);
                    return values.Length;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresExceptionTagsWithoutNoThrow()
    {
        const string Source = """
            namespace Sample;

            public static class Files
            {
                /// <exception cref="System.IO.IOException">The file cannot be read.</exception>
                public static string Read(string path) => path;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsConstructor()
    {
        const string Source = """
            namespace Sample;

            public class Reader
            {
                /// <exception cref="System.IO.IOException">The file cannot be read.</exception>
                /// <{|#0:nothrow|}/>
                public Reader()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'nothrow' is not valid in constructor 'Reader', which documents exceptions")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPrimaryConstructor()
    {
        const string Source = """
            namespace Sample;

            /// <exception cref="System.IO.IOException">The file cannot be read.</exception>
            /// <{|#0:nothrow|}/>
            public class Reader(string path);
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'nothrow' is not valid in constructor 'Reader', which documents exceptions")).ConfigureAwait(false);
    }

    [TestCase("", "", "getter")]
    [TestCase("", "accessor=\"set\"", "setter")]
    [TestCase("accessor=\"get\"", "", "getter")]
    [TestCase("accessor=\"set\"", "accessor=\"set\"", "setter")]
    public async Task TestReportsAccessor(string noThrowAttribute, string exceptionAttribute, string kind)
    {
        string Source = $$"""
            namespace Sample;

            public class Reader
            {
                /// <exception cref="System.IO.IOException" {{exceptionAttribute}}>The file cannot be accessed.</exception>
                /// <{|#0:nothrow|} {{noThrowAttribute}}/>
                public string Content { get; set; } = string.Empty;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Tag 'nothrow' is not valid in {kind} of property 'Content', which documents exceptions")).ConfigureAwait(false);
    }

    // A tag that conflicts for several accessors is reported once, naming the get accessor.
    [TestCase("public int this[string key] { get => 0; init { } }", "getter of indexer 'this[string]'")]
    [TestCase("public int Count { get; init; }", "getter of property 'Count'")]
    public async Task TestNamesGetterInMessage(string member, string name)
    {
        string Source = $$"""
            namespace Sample;

            public class Reader
            {
                /// <exception cref="System.IO.IOException">The file cannot be read.</exception>
                /// <{|#0:nothrow|}/>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Tag 'nothrow' is not valid in {name}, which documents exceptions")).ConfigureAwait(false);
    }

    [TestCase("public int Count { get; init; }", "init accessor of property 'Count'")]
    [TestCase("public int this[int index] { get => index; set { } }", "setter of indexer 'this[int]'")]
    [TestCase("public int this[int index] { get => index; init { } }", "init accessor of indexer 'this[int]'")]
    public async Task TestNamesSetAccessorInMessage(string member, string name)
    {
        string Source = $$"""
            namespace Sample;

            public class Reader
            {
                /// <exception cref="System.IO.IOException" accessor="set">The file cannot be read.</exception>
                /// <{|#0:nothrow|}/>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Tag 'nothrow' is not valid in {name}, which documents exceptions")).ConfigureAwait(false);
    }

    // Only the first nothrow tag that covers the accessor is reported.
    [Test]
    public async Task TestReportsFirstTagCoveringAccessor()
    {
        const string Source = """
            namespace Sample;

            public class Reader
            {
                /// <exception cref="System.IO.IOException" accessor="set">The file cannot be written.</exception>
                /// <nothrow accessor="get"/>
                /// <{|#0:nothrow|} accessor="set"/>
                /// <{|#1:nothrow|}/>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'nothrow' is not valid in setter of property 'Count', which documents exceptions"),
            AnalyzerVerifier.Diagnostic("CSV2009", 1, "Getter of property 'Count' has more than one 'nothrow' tag")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresTagsForDifferentAccessors()
    {
        const string Source = """
            namespace Sample;

            public class Reader
            {
                /// <exception cref="System.IO.IOException" accessor="set">The file cannot be written.</exception>
                /// <nothrow accessor="get"/>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // A tag whose accessor attribute is reported by CSV2011 covers no accessor.
    [TestCase("<exception cref=\"System.IO.IOException\" {|#0:accessor=\"Set\"|}>The file cannot be written.</exception>", "<nothrow/>")]
    [TestCase("<exception cref=\"System.IO.IOException\">The file cannot be written.</exception>", "<nothrow {|#0:accessor=\"Set\"|}/>")]
    public async Task TestIgnoresTagWithInvalidAccessor(string exceptionTag, string noThrowTag)
    {
        string Source = $$"""
            namespace Sample;

            public class Reader
            {
                /// {{exceptionTag}}
                /// {{noThrowTag}}
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV2011", 0, "Attribute 'accessor' has the value 'Set', which is neither 'get' nor 'set'")).ConfigureAwait(false);
    }
}
