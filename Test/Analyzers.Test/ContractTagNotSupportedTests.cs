extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class ContractTagNotSupportedTests
{
    private const string Id = "CSV2000";

    [Test]
    public async Task TestReportsPreconditionOnConstructor()
    {
        const string Source = """
            namespace Sample;

            public class RecordList
            {
                /// <{|#0:precondition|} condition="count >= 0" exception="System.ArgumentOutOfRangeException">The count must not be negative.</precondition>
                public RecordList(int count)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'precondition' is not supported on constructor 'RecordList', only on methods")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPostconditionOnProperty()
    {
        const string Source = """
            namespace Sample;

            public class RecordList
            {
                /// <{|#0:postcondition|} condition="Count >= 0">The count is not negative.</postcondition>
                public int Count { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'postcondition' is not supported on property 'Count', only on methods")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresMethod()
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

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }
}
