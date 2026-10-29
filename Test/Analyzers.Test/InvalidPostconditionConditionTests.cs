extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class InvalidPostconditionConditionTests
{
    private const string Id = "CSV2006";

    [Test]
    public async Task TestReportsInvalidExpression()
    {
        const string Source = """
            namespace Sample;

            public static class Names
            {
                /// <postcondition {|#0:condition="result is whatever"|}>result must not be null.</postcondition>
                public static string Get() => string.Empty;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition 'result is whatever' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsResultOfVoidMethod()
    {
        const string Source = """
            namespace Sample;

            public static class Names
            {
                /// <postcondition {|#0:condition="result is not null"|}>The result is not null.</postcondition>
                public static void Clear()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition 'result is not null' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresValidCondition()
    {
        const string Source = """
            namespace Sample;

            public static class Names
            {
                /// <postcondition condition="result.Length >= 0">The result is not null.</postcondition>
                public static string Get() => string.Empty;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresResultOfTask()
    {
        const string Source = """
            using System.Threading.Tasks;

            namespace Sample;

            public static class Names
            {
                /// <postcondition condition="result.Length >= 0">The result is not null.</postcondition>
                public static Task<string> GetAsync() => Task.FromResult(string.Empty);
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresOutParameter()
    {
        const string Source = """
            namespace Sample;

            public static class Records
            {
                /// <postcondition condition="count >= 0">The count is not negative.</postcondition>
                public static void ReadRecords(out int count)
                {
                    count = 0;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresParameterNamedResult()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <postcondition condition="result.Length > 0">The text is not empty.</postcondition>
                public static int Parse(string result) => result.Length;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }
}
