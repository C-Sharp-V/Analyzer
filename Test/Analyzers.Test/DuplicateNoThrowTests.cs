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
}
