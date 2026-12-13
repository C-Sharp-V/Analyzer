extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class ConditionBindingTests
{
    private const string PreconditionId = "CSV2004";
    private const string PostconditionId = "CSV2006";
    private const string InvariantId = "CSV2014";

    // A warning promoted to an error is still a warning: a possible null dereference, a constant condition or an obsolete member.
    [Test]
    public async Task TestIgnoresWarningsPromotedToErrors()
    {
        const string Source = """
            #nullable enable
            namespace Sample;

            /// <summary>Reads a text.</summary>
            /// <invariant condition="Name is not null">The name is not null.</invariant>
            /// <invariant condition="Name.Length > 0">The name is not empty.</invariant>
            public class Reader
            {
                /// <summary>The greatest length.</summary>
                public const int Max = 1;

                /// <summary>Gets the name.</summary>
                public string Name { get; } = "a";

                /// <summary>Gets the length.</summary>
                [System.Obsolete("Use Name.")]
                public int Length => 1;

                /// <summary>Reads the text.</summary>
                /// <param name="text">The text.</param>
                /// <precondition condition="text is not null" cref="System.ArgumentNullException">The text is not null.</precondition>
                /// <precondition condition="text.Length > 0" cref="System.ArgumentException">The text is not empty.</precondition>
                /// <postcondition condition="Max > 0">The greatest length is positive.</postcondition>
                /// <postcondition condition="Length > 0">The length is positive.</postcondition>
                public void Read(string text)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyWarningsAsErrorsAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsErrorsWithWarningsAsErrors()
    {
        const string Source = """
            namespace Sample;

            /// <summary>Reads a text.</summary>
            public class Reader
            {
                /// <summary>Reads the text.</summary>
                /// <precondition {|#0:condition="missing > 0"|} cref="System.ArgumentException">The text is valid.</precondition>
                public void Read()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyWarningsAsErrorsAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(PreconditionId, 0, "Precondition 'missing > 0' is not a valid condition")).ConfigureAwait(false);
    }

    // An out parameter is assigned after the call, and so are its fields and properties.
    [TestCase("(int Min, int Max)", "range.Min == 0")]
    [TestCase("Range", "range.Min == 0")]
    [TestCase("Range", "range.Max == 0")]
    [TestCase("Range", "range is { Min: 0, Max: 0 }")]
    public async Task TestIgnoresStateOfOutParameterInPostcondition(string type, string condition)
    {
        string Source = $$"""
            namespace Sample;

            public struct Range
            {
                public int Min;

                public int Max { get; set; }
            }

            public static class Ranges
            {
                /// <postcondition condition="{{condition}}">The range is valid.</postcondition>
                public static void Get(out {{type}} range) => range = default;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsStateOfOutParameterInPrecondition()
    {
        const string Condition = "range.Min == 0";
        const string Source = $$"""
            namespace Sample;

            public static class Ranges
            {
                /// <precondition {|#0:condition="{{Condition}}"|} cref="System.ArgumentException">The range is valid.</precondition>
                public static void Get(out (int Min, int Max) range) => range = default;
            }
            """;

        await VerifyReportedAsync(Source, PreconditionId, $"Precondition '{Condition}' is not a valid condition").ConfigureAwait(false);
    }

    // Before C# 11, the compiler reports the state of a structure that is not assigned yet, which it is after the call.
    [TestCase("Size == size")]
    [TestCase("Field == size")]
    [TestCase("Twice == 2 * size")]
    [TestCase("this is { Size: > 0 }")]
    public async Task TestIgnoresStateOfStructureInConstructorPostcondition(string condition)
    {
        string Source = $$"""
            namespace Sample
            {
                public struct Box
                {
                    public int Field;

                    /// <postcondition condition="{{condition}}">The size is the given size.</postcondition>
                    public Box(int size)
                    {
                        Size = size;
                        Field = size;
                    }

                    public int Size { get; }

                    public int Twice => 2 * Size;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, LanguageVersion.CSharp10, isCSharpV: true).ConfigureAwait(false);
        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    // The accessors of a property are in the unsafe or experimental context of the property.
    [TestCase("public unsafe int* First => null;", "result is null || *result >= 0")]
    [TestCase("public unsafe int* this[int index] => null;", "result is null || result[0] >= index")]
    [TestCase("[System.Diagnostics.CodeAnalysis.Experimental(\"EXP1\")] public int First => Extra;", "result == Extra")]
    public async Task TestIgnoresContextOfProperty(string property, string condition)
    {
        string Source = $$"""
            namespace Sample;

            public class Reader
            {
                /// <postcondition condition="{{condition}}">The value is valid.</postcondition>
                {{property}}

                [System.Diagnostics.CodeAnalysis.Experimental("EXP1")]
                public static int Extra => 1;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    // A member initializer sets a member of a new object, and is not an assignment.
    [TestCase("result == this with { X = x }")]
    [TestCase("result == this with { }")]
    [TestCase("result != new Point(x, 0) { Y = Y }")]
    [TestCase("new Grid { [0] = x }.Items.Count == 1")]
    [TestCase("new Grid { Items = new() { [0] = x } }.Items.Count == 1")]
    public async Task TestIgnoresMemberInitializer(string condition)
        => await VerifyInitializerAsync(condition, isReported: false).ConfigureAwait(false);

    // A nested initializer without new changes an existing object, and the client must be able to use the accessor that sets the member.
    [TestCase("result == this with { X = (Other = x) }")]
    [TestCase("new Grid { Items = { [0] = x } }.Items.Count == 1")]
    [TestCase("new Grid { Hidden = x }.Items.Count == 1")]
    public async Task TestReportsInitializerWithSideEffect(string condition)
        => await VerifyInitializerAsync(condition, isReported: true).ConfigureAwait(false);

    // The name of a member is a constant, and does not use the object.
    [TestCase("name != nameof(Count)")]
    [TestCase("name != nameof(this.Count)")]
    [TestCase("name != nameof(Reader.Count)")]
    public async Task TestIgnoresNameOfMemberInConstructorPrecondition(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public class Reader
            {
                /// <precondition condition="{{condition}}" cref="System.ArgumentException">The name is not reserved.</precondition>
                public Reader(string name)
                {
                }

                public int Count => 1;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    // C# doesn't allow a derived type to name a protected member through another type, or a client to name a member it cannot access.
    [TestCase("name != nameof(other.Size)", "protected")]
    [TestCase("name != nameof(Reader.Size)", "protected")]
    [TestCase("name != nameof(Size)", "public")]
    public async Task TestReportsNameOfMemberThatClientsCannotName(string condition, string accessibility)
    {
        string Source = $$"""
            namespace Sample;

            public class Reader
            {
                protected int Size => 1;

                /// <precondition {|#0:condition="{{condition}}"|} cref="System.ArgumentException">The name is not reserved.</precondition>
                {{accessibility}} void Read(string name, Reader other)
                {
                }
            }
            """;

        await VerifyReportedAsync(Source, PreconditionId, $"Precondition '{condition}' is not a valid condition").ConfigureAwait(false);
    }

    // As in any code, a lambda or a query cannot use a member of a structure through this.
    [TestCase("System.Array.TrueForAll(Items, i => i > Min)")]
    [TestCase("(from i in Items where i > Min select i).Any()")]
    public async Task TestReportsLambdaUsingStructureMember(string condition)
    {
        string Source = CreateStructureSource($"{{|#0:condition=\"{condition}\"|}}");

        await VerifyReportedAsync(Source, InvariantId, $"Invariant '{condition}' is not a valid condition").ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresLambdaUsingCopyOfStructureMember()
    {
        string Source = CreateStructureSource("condition=\"Min is int min &amp;&amp; System.Array.TrueForAll(Items, i => i > min)\"");

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [TestCase("out")]
    [TestCase("in")]
    [TestCase("ref")]
    public async Task TestReportsLambdaUsingParameterPassedByReference(string modifier)
    {
        const string Condition = "System.Array.TrueForAll(items, i => i != value)";
        string Source = CreateReferenceSource(modifier, $"{{|#0:condition=\"{Condition}\"|}}");

        await VerifyReportedAsync(Source, PostconditionId, $"Postcondition '{Condition}' is not a valid condition").ConfigureAwait(false);
    }

    [TestCase("out")]
    [TestCase("in")]
    [TestCase("ref")]
    public async Task TestIgnoresLambdaUsingCopyOfParameterPassedByReference(string modifier)
    {
        string Source = CreateReferenceSource(modifier, "condition=\"value is int copy &amp;&amp; System.Array.TrueForAll(items, i => i != copy)\"");

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    private static string CreateStructureSource(string attribute) => $$"""
        using System.Linq;

        namespace Sample;

        /// <invariant {{attribute}}>Every item is above the minimum.</invariant>
        public readonly struct Range
        {
            public int Min { get; init; }

            public int[] Items { get; init; }
        }
        """;

    private static string CreateReferenceSource(string modifier, string attribute) => $$"""
        namespace Sample;

        public static class Reader
        {
            /// <postcondition {{attribute}}>No item is the value.</postcondition>
            public static void Read(int[] items, {{modifier}} int value)
            {
                {{(modifier == "out" ? "value = 0;" : string.Empty)}}
            }
        }
        """;

    private static async Task VerifyInitializerAsync(string condition, bool isReported)
    {
        string Attribute = isReported ? $"{{|#0:condition=\"{condition}\"|}}" : $"condition=\"{condition}\"";
        string Source = $$"""
            using System.Collections.Generic;

            namespace Sample;

            public class Grid
            {
                public Dictionary<int, int> Items { get; set; } = new();

                public int Hidden { get; internal set; }

                public int this[int index]
                {
                    get => Items[index];
                    set => Items[index] = value;
                }
            }

            public record Point(int X, int Y)
            {
                public int Other { get; set; }

                /// <postcondition {{Attribute}}>The point is moved.</postcondition>
                public Point MoveTo(int x) => this with { X = x };
            }
            """;

        if (isReported)
            await VerifyReportedAsync(Source, PostconditionId, $"Postcondition '{condition}' is not a valid condition").ConfigureAwait(false);
        else
            await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    private static async Task VerifyReportedAsync(string source, string id, string message)
        => await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(source, isCSharpV: true, AnalyzerVerifier.Diagnostic(id, 0, message)).ConfigureAwait(false);
}
