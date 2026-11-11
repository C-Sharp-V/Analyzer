extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class MalformedNoThrowTests
{
    private const string Id = "CSV2008";

    [TestCase("<nothrow/>")]
    [TestCase("<nothrow />")]
    [TestCase("<nothrow></nothrow>")]
    [TestCase("<nothrow>   </nothrow>")]
    [TestCase("<nothrow><![CDATA[  ]]></nothrow>")]
    [TestCase("<nothrow><!-- The method does not throw. --></nothrow>")]
    [TestCase("<nothrow><?target data?></nothrow>")]
    public async Task TestIgnoresWellFormedNoThrow(string tag)
    {
        string Source = $$"""
            namespace Sample;

            public static class Numbers
            {
                /// {{tag}}
                public static int Sum(int a, int b) => a + b;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // The /// prefixes of the lines between the start tag and the end tag are not content.
    [Test]
    public async Task TestIgnoresNoThrowOnSeveralLines()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <nothrow>
                ///
                /// </nothrow>
                public static int Sum(int a, int b) => a + b;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("<nothrow {|#0:cref=\"System.IO.IOException\"|}/>", "cref")]
    [TestCase("<nothrow {|#0:reason=\"none\"|}></nothrow>", "reason")]
    [TestCase("<nothrow {|#0:x:reason=\"none\"|}/>", "x:reason")]
    [TestCase("<nothrow {|#0:first=\"1\"|} second=\"2\"/>", "first")]
    [TestCase("<nothrow {|#0:reason=\"none\"|}>The method does not throw.</nothrow>", "reason")]
    public async Task TestReportsAttribute(string tag, string attributeName)
    {
        string Source = $$"""
            namespace Sample;

            public static class Numbers
            {
                /// {{tag}}
                public static int Sum(int a, int b) => a + b;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Tag 'nothrow' has an unknown '{attributeName}' attribute")).ConfigureAwait(false);
    }

    // Content is reported even when it doesn't end with a period, and the description rule (CSV2007) doesn't apply.
    [TestCase("<{|#0:nothrow|}>The method does not throw.</nothrow>")]
    [TestCase("<{|#0:nothrow|}>The method does not throw</nothrow>")]
    [TestCase("<{|#0:nothrow|}>&amp;</nothrow>", TestName = "{m}(EntityContent)")]
    [TestCase("<{|#0:nothrow|}><see langword=\"null\"/></nothrow>")]
    [TestCase("<{|#0:nothrow|}><c>none</c></nothrow>")]
    [TestCase("<{|#0:nothrow|}><![CDATA[none]]></nothrow>")]
    [TestCase("<{|#0:nothrow|}><!-- Comment. -->none</nothrow>")]
    public async Task TestReportsContent(string tag)
    {
        string Source = $$"""
            namespace Sample;

            public static class Numbers
            {
                /// {{tag}}
                public static int Sum(int a, int b) => a + b;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'nothrow' must be empty")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsContentOnSeveralLines()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <{|#0:nothrow|}>
                /// The method does not throw.
                /// </nothrow>
                public static int Sum(int a, int b) => a + b;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'nothrow' must be empty")).ConfigureAwait(false);
    }

    // A tag with a prefix is not a contract tag, even if its local name is the name of one.
    [Test]
    public async Task TestIgnoresPrefixedTag()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <x:nothrow reason="none">The method does not throw.</x:nothrow>
                public static int Sum(int a, int b) => a + b;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // A tag nested in another one is not a contract tag.
    [Test]
    public async Task TestIgnoresNestedTag()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <summary>Computes a sum, see <nothrow reason="none">here</nothrow>.</summary>
                public static int Sum(int a, int b) => a + b;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("<nothrow accessor=\"get\"/>")]
    [TestCase("<nothrow accessor=\"set\"></nothrow>")]
    public async Task TestIgnoresAccessorAttribute(string tag)
    {
        string Source = $$"""
            namespace Sample;

            public class Numbers
            {
                /// {{tag}}
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // The first attribute other than accessor is reported, and an attribute with a prefix is not the accessor attribute.
    [TestCase("<nothrow accessor=\"get\" {|#0:cref=\"System.IO.IOException\"|}/>", "cref")]
    [TestCase("<nothrow {|#0:x:accessor=\"get\"|}/>", "x:accessor")]
    public async Task TestReportsAttributeOtherThanAccessor(string tag, string attributeName)
    {
        string Source = $$"""
            namespace Sample;

            public class Numbers
            {
                /// {{tag}}
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Tag 'nothrow' has an unknown '{attributeName}' attribute")).ConfigureAwait(false);
    }
}
