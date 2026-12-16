extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class OldOperatorConditionTests
{
    private const string Id = "CSV2006";

    [TestCase("Count == old -Count")]
    [TestCase("Count == old old Count")]
    [TestCase("Count == old")]
    [TestCase("Count == old (old Count)")]
    [TestCase("nameof(old Count).Length > 0")]
    [TestCase("Count is int old")]
    [TestCase("old null == null")]
    [TestCase("old default == default")]
    [TestCase("old [] == null")]
    [TestCase("old new() == null")]
    [TestCase("old (() => 1) != null")]
    [TestCase("old ((int x) => x) != null")]
    [TestCase("old Increment != null")]
    [TestCase("System.Linq.Enumerable.All(Items, i => old i > 0)")]
    [TestCase("Count is int n && old n == n")]
    [TestCase("System.Linq.Enumerable.Any(from i in Items select old i > 0)")]
    public async Task TestReportsInvalidOld(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public class Counter
            {
                public int Count { get; private set; }

                public int[] Items { get; } = [];

                /// <postcondition {|#0:condition="{{condition}}"|}>The count is valid.</postcondition>
                public void Increment() => Count++;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Postcondition '{condition}' is not a valid condition")).ConfigureAwait(false);
    }

    [TestCase("result == old result")]
    [TestCase("result.Length > old result.Length")]
    [TestCase("result.Length > old (Name + result).Length")]
    public async Task TestReportsResultInOperand(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public class Names
            {
                public string Name { get; private set; } = string.Empty;

                /// <postcondition {|#0:condition="{{condition}}"|}>The result is valid.</postcondition>
                public string Next() => Name += "x";
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Postcondition '{condition}' is not a valid condition")).ConfigureAwait(false);
    }

    [TestCase("count == old count")]
    [TestCase("count == old (count + 1)")]
    public async Task TestReportsOutParameterInOperand(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public static class Counter
            {
                /// <postcondition {|#0:condition="{{condition}}"|}>The count is valid.</postcondition>
                public static void Get(out int count) => count = 0;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Postcondition '{condition}' is not a valid condition")).ConfigureAwait(false);
    }

    [TestCase("Count == old Count + 1")]
    [TestCase("Total == old Total + 1")]
    [TestCase("-old Count <= 0")]
    [TestCase("!old IsEmpty || Count > 0")]
    [TestCase("old Count >= 0 && old (Count + 1) > 0")]
    [TestCase("System.Linq.Enumerable.Count(Items, i => i > old Count) >= 0")]
    [TestCase("old System.Linq.Enumerable.Count(Items, i => i > 0) >= 0")]
    [TestCase("old (Count is int n ? n : 0) >= 0")]
    [TestCase("Count > 1 implies Count == old Count + 1")]
    [TestCase("@old == old @old")]
    [TestCase("nameof(@old).Length > 0")]
    [TestCase("Count is int @old && @old > 0")]
    public async Task TestIgnoresValidOld(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public class Counter
            {
                public int Total;

                public int Count { get; private set; }

                public bool IsEmpty => Count == 0;

                public int[] Items { get; } = [];

                public int old { get; set; }

                /// <postcondition condition="{{condition}}">The count is valid.</postcondition>
                public void Increment()
                {
                    Count++;
                    Total++;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresOldWithResult()
    {
        const string Source = """
            namespace Sample;

            public class Counter
            {
                public int Count { get; private set; }

                /// <postcondition condition="result == old Count + 1">The new count is returned.</postcondition>
                public int Increment() => ++Count;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [TestCase("ref int total")]
    [TestCase("in int total")]
    [TestCase("ref readonly int total")]
    public async Task TestIgnoresParameterPassedByReference(string parameter)
    {
        string Source = $$"""
            namespace Sample;

            public static class Counter
            {
                /// <postcondition condition="total == old total">The total does not change.</postcondition>
                public static void Check({{parameter}})
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresThisInStruct()
    {
        const string Source = """
            namespace Sample;

            public struct Point
            {
                public int X { get; private set; }

                /// <postcondition condition="!Equals(old this)">The point has moved.</postcondition>
                public void Move() => X++;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [TestCase("")]
    [TestCase(" accessor=\"get\"")]
    [TestCase(" accessor=\"set\"")]
    public async Task TestIgnoresValidOldOnAccessor(string accessorAttribute)
    {
        string Source = $$"""
            namespace Sample;

            public class Counter
            {
                /// <postcondition condition="Count == old Count"{{accessorAttribute}}>The count is valid.</postcondition>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsValueInGetter()
    {
        const string Condition = "Count == old value";
        const string Source = $$"""
            namespace Sample;

            public class Counter
            {
                /// <postcondition {|#0:condition="{{Condition}}"|}>The count is the value.</postcondition>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Postcondition '{Condition}' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresOldInPrecondition()
    {
        const string Source = """
            namespace Sample;

            public static class Counter
            {
                /// <precondition condition="old > 0" cref="System.ArgumentOutOfRangeException">The old count is positive.</precondition>
                public static void Check(int old)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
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
    public async Task TestIgnoresOldWithoutCSharpV()
    {
        const string Source = """
            namespace Sample;

            public class Counter
            {
                public int Count { get; private set; }

                /// <postcondition condition="Count == old -Count">The count is negated.</postcondition>
                public void Negate() => Count = -Count;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }
}
