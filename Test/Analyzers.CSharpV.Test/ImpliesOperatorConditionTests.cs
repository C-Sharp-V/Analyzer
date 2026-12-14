extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System;
using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

// The C#V compiler hosts the analyzer during a build. It knows the implies operator, and a condition that uses it is checked.
[TestFixture]
internal sealed class ImpliesOperatorConditionTests
{
    [TestCase("IsOpen implies IsReady")]
    [TestCase("IsOpen implies IsReady implies IsOpen")]
    [TestCase("IsOpen || IsReady implies IsOpen")]
    [TestCase("!(IsOpen implies IsReady)")]
    [TestCase("(IsOpen) implies IsReady")]
    [TestCase("(IsOpen) implies (IsReady)")]
    [TestCase("Item is string implies IsReady")]
    [TestCase("Item is string implies (IsReady)")]
    [TestCase("Item is string s implies s.Length > 0")]
    [TestCase("System.Linq.Enumerable.All(Items, i => i > 1 implies i > 0)")]
    public async Task TestIgnoresValidImpliesInPrecondition(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public sealed class Reader
            {
                public bool IsOpen { get; }

                public bool IsReady { get; }

                public object Item { get; } = string.Empty;

                public int[] Items { get; } = [];

                /// <precondition condition="{{condition}}" cref="System.ArgumentException">The reader is valid.</precondition>
                public void Read()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [TestCase("IsOpen implies IsReady")]
    [TestCase("IsOpen implies IsReady implies IsOpen")]
    [TestCase("IsOpen || IsReady implies IsOpen")]
    [TestCase("!(IsOpen implies IsReady)")]
    [TestCase("(IsOpen) implies IsReady")]
    [TestCase("(IsOpen) implies (IsReady)")]
    [TestCase("Item is string implies IsReady")]
    [TestCase("Item is string implies (IsReady)")]
    [TestCase("Item is string s implies s.Length > 0")]
    [TestCase("System.Linq.Enumerable.All(Items, i => i > 1 implies i > 0)")]
    public async Task TestIgnoresValidImpliesInPostcondition(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public sealed class Reader
            {
                public bool IsOpen { get; }

                public bool IsReady { get; }

                public object Item { get; } = string.Empty;

                public int[] Items { get; } = [];

                /// <postcondition condition="{{condition}}">The reader is valid.</postcondition>
                public void Read()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [TestCase("IsOpen implies IsReady")]
    [TestCase("IsOpen implies IsReady implies IsOpen")]
    [TestCase("IsOpen || IsReady implies IsOpen")]
    [TestCase("!(IsOpen implies IsReady)")]
    [TestCase("(IsOpen) implies IsReady")]
    [TestCase("(IsOpen) implies (IsReady)")]
    [TestCase("Item is string implies IsReady")]
    [TestCase("Item is string implies (IsReady)")]
    [TestCase("Item is string s implies s.Length > 0")]
    [TestCase("System.Linq.Enumerable.All(Items, i => i > 1 implies i > 0)")]
    public async Task TestIgnoresValidImpliesInInvariant(string condition)
    {
        string Source = $$"""
            namespace Sample;

            /// <invariant condition="{{condition}}">The reader is valid.</invariant>
            public sealed class Reader
            {
                public bool IsOpen { get; }

                public bool IsReady { get; }

                public object Item { get; } = string.Empty;

                public int[] Items { get; } = [];
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [TestCase("IsOpen implies missing")]
    [TestCase("IsOpen implies Items.Length")]
    [TestCase("IsOpen implies")]
    public async Task TestReportsInvalidImpliesInPrecondition(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public sealed class Reader
            {
                public bool IsOpen { get; }

                public bool IsReady { get; }

                public object Item { get; } = string.Empty;

                public int[] Items { get; } = [];

                /// <precondition {|#0:condition="{{condition}}"|} cref="System.ArgumentException">The reader is valid.</precondition>
                public void Read()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic("CSV2004", 0, $"Precondition '{condition}' is not a valid condition")).ConfigureAwait(false);
    }

    [TestCase("IsOpen implies missing")]
    [TestCase("IsOpen implies Items.Length")]
    [TestCase("IsOpen implies")]
    public async Task TestReportsInvalidImpliesInPostcondition(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public sealed class Reader
            {
                public bool IsOpen { get; }

                public bool IsReady { get; }

                public object Item { get; } = string.Empty;

                public int[] Items { get; } = [];

                /// <postcondition {|#0:condition="{{condition}}"|}>The reader is valid.</postcondition>
                public void Read()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic("CSV2006", 0, $"Postcondition '{condition}' is not a valid condition")).ConfigureAwait(false);
    }

    [TestCase("IsOpen implies missing")]
    [TestCase("IsOpen implies Items.Length")]
    [TestCase("IsOpen implies")]
    public async Task TestReportsInvalidImpliesInInvariant(string condition)
    {
        string Source = $$"""
            namespace Sample;

            /// <invariant {|#0:condition="{{condition}}"|}>The reader is valid.</invariant>
            public sealed class Reader
            {
                public bool IsOpen { get; }

                public bool IsReady { get; }

                public object Item { get; } = string.Empty;

                public int[] Items { get; } = [];
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic("CSV2014", 0, $"Invariant '{condition}' is not a valid condition")).ConfigureAwait(false);
    }

    [TestCase("implies")]
    [TestCase("implies && @implies")]
    public async Task TestIgnoresParameterNamedImplies(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public static class Reader
            {
                /// <precondition condition="{{condition.Replace("&", "&amp;", StringComparison.Ordinal)}}" cref="System.ArgumentException">The value is true.</precondition>
                public static void Read(bool implies)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresImpliesWithOld()
    {
        const string Source = """
            namespace Sample;

            public class Counter
            {
                public int Count { get; private set; }

                /// <postcondition condition="old Count > 0 implies Count > 0">The count stays positive.</postcondition>
                public void Increment() => Count++;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }
}
