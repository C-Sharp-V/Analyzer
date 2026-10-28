extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class InvalidPreconditionConditionTests
{
    private const string Id = "CSV2004";

    [Test]
    public async Task TestReportsInvalidExpression()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <precondition {|#0:condition="x is whatever"|} exception="System.ArgumentNullException">x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition 'x is whatever' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsSideEffect()
    {
        const string Source = """
            namespace Sample;

            public static class Records
            {
                /// <precondition {|#0:condition="count++ > 0"|} exception="System.ArgumentOutOfRangeException">The count must be positive.</precondition>
                public static void ReadRecords(int count)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition 'count++ > 0' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsEmptyCondition()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <precondition {|#0:condition=""|} exception="System.ArgumentNullException">x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition '' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPrivateMember()
    {
        const string Source = """
            namespace Sample;

            public class Records
            {
                private int Limit = 10;

                /// <precondition {|#0:condition="count <= Limit"|} exception="System.ArgumentOutOfRangeException">The count must not exceed the limit.</precondition>
                public void ReadRecords(int count)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition 'count <= Limit' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresValidCondition()
    {
        const string Source = """
            namespace Sample;

            public static class Records
            {
                /// <precondition condition="count >= 0" exception="System.ArgumentOutOfRangeException">The count must not be negative.</precondition>
                public static void ReadRecords(int count)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresStandardCompiler()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <precondition condition="x is whatever" exception="System.ArgumentNullException">x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }
}
