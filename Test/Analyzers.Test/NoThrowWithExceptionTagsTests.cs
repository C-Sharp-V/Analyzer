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
}
