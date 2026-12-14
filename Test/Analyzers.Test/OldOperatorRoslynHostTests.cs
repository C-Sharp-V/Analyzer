extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System;
using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

// Roslyn hosts the analyzer in an editor, also for a project built with the C#V compiler. It does not know the old operator, and a condition that uses it is checked only during the build.
// The tests of the operator with the C#V compiler are in the test project that references it.
[TestFixture]
internal sealed class OldOperatorRoslynHostTests
{
    private const string Id = "CSV2006";

    [TestCase("Count == old Count + 1")]
    [TestCase("old Count == Count - 1")]
    [TestCase("old (Count) == Count - 1")]
    [TestCase("Count == old this.Count + 1")]
    [TestCase("!(old Count == Count)")]
    [TestCase("item is string ? old Count == 0 : Count == 0")]
    [TestCase("item is string ? old (Count) == 0 : Count == 0")]
    [TestCase("(item is string ? old Count : 0) == 0")]
    [TestCase("System.Linq.Enumerable.All(Items, i => i > old Count)")]
    [TestCase("$'{old Count}'.Length > 0")]
    [TestCase("Count == old -Count")]
    [TestCase("Count == old")]
    public async Task TestIgnoresOldOperator(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public class Counter
            {
                public int Count { get; private set; }

                public int[] Items { get; } = [];

                /// <postcondition condition="{{condition.Replace("'", "&quot;", StringComparison.Ordinal)}}">The count is incremented.</postcondition>
                public void Increment(object item) => Count++;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [TestCase("missing > 0")]
    [TestCase("@old > missing")]
    [TestCase("@old >")]
    public async Task TestReportsInvalidConditionWithoutOperator(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public static class Counter
            {
                /// <postcondition {|#0:condition="{{condition}}"|}>The count is valid.</postcondition>
                public static void Check(int @old)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Postcondition '{condition}' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsOldInPrecondition()
    {
        const string Condition = "old Count > 0";
        const string Source = $$"""
            namespace Sample;

            public class Counter
            {
                public int Count { get; private set; }

                /// <precondition {|#0:condition="{{Condition}}"|} cref="System.ArgumentException">The count is positive.</precondition>
                public void Decrement() => Count--;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic("CSV2004", 0, $"Precondition '{Condition}' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsOldInInvariant()
    {
        const string Condition = "old Count > 0";
        const string Source = $$"""
            namespace Sample;

            /// <invariant {|#0:condition="{{Condition}}"|}>The count is positive.</invariant>
            public class Counter
            {
                public int Count { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic("CSV2014", 0, $"Invariant '{Condition}' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsOtherConditionOfSameMember()
    {
        const string Condition = "missing > 0";
        const string Source = $$"""
            namespace Sample;

            public class Counter
            {
                public int Count { get; private set; }

                /// <postcondition condition="Count == old Count + 1">The count is incremented.</postcondition>
                /// <postcondition {|#0:condition="{{Condition}}"|}>The count is positive.</postcondition>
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
