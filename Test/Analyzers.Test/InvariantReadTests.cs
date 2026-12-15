extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class InvariantReadTests
{
    private const string Id = "CSV2015";

    // State that can change is found however it is read: through a method group, a pattern, an index or a partial property.
    [TestCase("Items.All(IsValid)", "method 'IsValid'")]
    [TestCase("this is { Count: >= 0 }", "property 'Count'")]
    [TestCase("this is not { Count: 1 }", "property 'Count'")]
    [TestCase("this is { Count: 1 } or { Field: 2 }", "property 'Count'")]
    [TestCase("this is { Field: 2 }", "field 'Field'")]
    [TestCase("this is (> 0, > 0)", "method 'Deconstruct'")]
    [TestCase("this switch { { Count: 1 } => true, _ => false }", "property 'Count'")]
    [TestCase("this[^1] > 0", "indexer 'this'")]
    [TestCase("this is [> 0, ..]", "indexer 'this'")]
    [TestCase("Total >= 0", "property 'Total'")]
    public async Task TestReportsMutableState(string condition, string member)
        => await VerifyTableAsync(condition, member, isReported: true).ConfigureAwait(false);

    // The state of another value is not examined, and nameof reads nothing.
    [TestCase("Other is { Count: >= 0 }")]
    [TestCase("this is { Other: { Count: >= 0 } }")]
    [TestCase("this is { Other.Count: >= 0 }")]
    [TestCase("this is { Size: > 0 }")]
    [TestCase("Other is (> 0, > 0)")]
    [TestCase("Other switch { { Count: 1 } => true, _ => false }")]
    [TestCase("Other[^1] > 0")]
    [TestCase("Other is [> 0, ..]")]
    [TestCase("nameof(Count).Length > 0")]
    [TestCase("nameof(IsValid).Length > 0")]
    [TestCase("Items.All(IsPositive)")]
    [TestCase("Items.All(Other.IsValid)")]
    [TestCase("Other.Changed is null")]
    [TestCase("Fixed > 0")]
    public async Task TestIgnoresImmutableState(string condition)
        => await VerifyTableAsync(condition, string.Empty, isReported: false).ConfigureAwait(false);

    // The method that the compiler gives to a record reads its positional properties.
    [TestCase("record", false)]
    [TestCase("readonly record struct", false)]
    [TestCase("record struct", true)]
    public async Task TestChecksDeconstructMethodOfRecord(string kind, bool isReported)
    {
        const string Condition = "this is (> 0, > 0)";
        string Source = $$"""
            namespace Sample;

            /// <invariant {{CreateAttribute(Condition, isReported)}}>The point is valid.</invariant>
            public {{kind}} Point(int X, int Y);
            """;

        await VerifyAsync(Source, Condition, "method 'Deconstruct'", isReported).ConfigureAwait(false);
    }

    // A property that can be overridden can change, whatever its accessors in this class.
    [TestCase("abstract class Shape", "public abstract int Size { get; }", true)]
    [TestCase("class Shape", "public virtual int Size { get; }", true)]
    [TestCase("class Shape : Root", "public override int Size { get; }", true)]
    [TestCase("class Shape : Root", "public sealed override int Size { get; }", false)]
    [TestCase("sealed class Shape : Root", "public override int Size { get; }", false)]
    [TestCase("class Shape : Root", "public new int Size { get; }", false)]
    [TestCase("class Shape : Root", "", true)]
    [TestCase("sealed class Shape : Root", "", false)]
    public async Task TestChecksPropertyThatCanBeOverridden(string type, string property, bool isReported)
    {
        const string Condition = "Size >= 0";
        string Source = $$"""
            namespace Sample;

            public class Root
            {
                public virtual int Size { get; }
            }

            /// <invariant {{CreateAttribute(Condition, isReported)}}>The size is not negative.</invariant>
            public {{type}}
            {
                {{property}}
            }
            """;

        await VerifyAsync(Source, Condition, "property 'Size'", isReported).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsInterfaceProperty()
    {
        const string Condition = "((IShape)this).Size >= 0";
        const string Source = $$"""
            namespace Sample;

            public interface IShape
            {
                int Size { get; }
            }

            /// <invariant {|#0:condition="{{Condition}}"|}>The size is not negative.</invariant>
            public sealed class Shape : IShape
            {
                public int Size { get; }
            }
            """;

        await VerifyAsync(Source, Condition, "property 'Size'", isReported: true).ConfigureAwait(false);
    }

    private static async Task VerifyTableAsync(string condition, string member, bool isReported)
    {
        string Source = $$"""
            using System.Linq;

            namespace Sample;

            /// <invariant {{CreateAttribute(condition, isReported)}}>The table is valid.</invariant>
            public partial class Table
            {
                public int Field;

                public int[] Items { get; } = { };

                public int Size { get; }

                public Table Other { get; }

                public int Count { get; set; }

                public partial int Total { get; }

                public partial int Total => Count;

                public static int Fixed { get; }

                public event System.Action? Changed;

                public int this[int index] => index;

                public void Deconstruct(out int first, out int second) => (first, second) = (Count, Count);

                private bool IsValid(int item) => item <= Count;

                private static bool IsPositive(int item) => item > 0;
            }
            """;

        await VerifyAsync(Source, condition, member, isReported).ConfigureAwait(false);
    }

    private static string CreateAttribute(string condition, bool isReported)
        => isReported ? $"{{|#0:condition=\"{condition}\"|}}" : $"condition=\"{condition}\"";

    private static async Task VerifyAsync(string source, string condition, string member, bool isReported)
    {
        if (isReported)
        {
            await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
                source,
                isCSharpV: true,
                AnalyzerVerifier.Diagnostic(Id, 0, $"Invariant '{condition}' reads {member}, which can change after construction")).ConfigureAwait(false);
        }
        else
        {
            await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(source, isCSharpV: true).ConfigureAwait(false);
        }
    }
}
