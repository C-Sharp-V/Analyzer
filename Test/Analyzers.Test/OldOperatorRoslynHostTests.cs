extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

// Roslyn hosts the analyzer in an editor, also for a project built with the C#V compiler. It does not know the old operator, and a condition that uses it has a syntax error.
// The tests of the operator with the C#V compiler are in the test project that references it.
[TestFixture]
internal sealed class OldOperatorRoslynHostTests
{
    private const string Id = "CSV2006";

    [Test]
    public async Task TestReportsOldOperator()
    {
        const string Condition = "Count == old Count + 1";
        const string Source = $$"""
            namespace Sample;

            public class Counter
            {
                public int Count { get; private set; }

                /// <postcondition {|#0:condition="{{Condition}}"|}>The count is incremented.</postcondition>
                public void Increment() => Count++;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Postcondition '{Condition}' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresOldOperatorWithoutCSharpV()
    {
        const string Source = """
            namespace Sample;

            public class Counter
            {
                public int Count { get; private set; }

                /// <postcondition condition="Count == old Count + 1">The count is incremented.</postcondition>
                public void Increment() => Count++;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }
}
