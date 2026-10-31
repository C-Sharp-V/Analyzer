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

    [TestCase("~RecordList() { }", "finalizer", "RecordList")]
    [TestCase("public static RecordList operator +(RecordList a, RecordList b) => a;", "operator", "+")]
    [TestCase("public static implicit operator int(RecordList list) => 0;", "conversion operator", "int")]
    [TestCase("public int this[int index] => index;", "indexer", "this")]
    [TestCase("public event System.Action Changed { add { } remove { } }", "event", "Changed")]
    [TestCase("public event System.Action Cleared;", "event", "Cleared")]
    [TestCase("public int Count;", "field", "Count")]
    [TestCase("public record Item;", "record", "Item")]
    [TestCase("public record struct Pair;", "record struct", "Pair")]
    [TestCase("public class Node { }", "class", "Node")]
    [TestCase("public struct Point { }", "struct", "Point")]
    [TestCase("public interface IItem { }", "interface", "IItem")]
    [TestCase("public enum Kind { First }", "enum", "Kind")]
    [TestCase("public delegate void Handler();", "delegate", "Handler")]
    public async Task TestReportsPreconditionOnMember(string member, string kind, string name)
    {
        string Source = $$"""
            namespace Sample;

            public class RecordList
            {
                /// <{|#0:precondition|} condition="true" exception="System.ArgumentException">The arguments are valid.</precondition>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Tag 'precondition' is not supported on {kind} '{name}', only on methods")).ConfigureAwait(false);
    }

    [TestCase("extension(string text)", "public int Size => text.Length;", "string")]
    [TestCase("extension(string)", "public static int Zero => 0;", "string")]
    [TestCase("extension<T>(System.Collections.Generic.IEnumerable<T> items)", "public bool IsEmpty => !System.Linq.Enumerable.Any(items);", "System.Collections.Generic.IEnumerable<T>")]
    public async Task TestReportsPreconditionOnExtensionBlock(string declaration, string member, string name)
    {
        string Source = $$"""
            namespace Sample;

            public static class Extensions
            {
                /// <{|#0:precondition|} condition="true" exception="System.ArgumentException">The arguments are valid.</precondition>
                {{declaration}}
                {
                    {{member}}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Tag 'precondition' is not supported on extension block '{name}', only on methods")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPreconditionOnEnumMember()
    {
        const string Source = """
            namespace Sample;

            /// <summary>The kinds of records.</summary>
            public enum Kind
            {
                /// <{|#0:precondition|} condition="true" exception="System.ArgumentException">The arguments are valid.</precondition>
                First,
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'precondition' is not supported on enum member 'First', only on methods")).ConfigureAwait(false);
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
