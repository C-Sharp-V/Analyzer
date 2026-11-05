extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class ContractTagNotSupportedTests
{
    private const string Id = "CSV2000";

    [Test]
    public async Task TestReportsPreconditionOnStaticConstructor()
    {
        const string Source = """
            namespace Sample;

            public class RecordList
            {
                /// <{|#0:precondition|} condition="true" cref="System.ArgumentException">The arguments are valid.</precondition>
                static RecordList()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'precondition' is not supported on static constructor 'RecordList', only on methods, constructors, properties and indexers")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPostconditionOnStaticConstructor()
    {
        const string Source = """
            namespace Sample;

            public class RecordList
            {
                /// <{|#0:postcondition|} condition="true">The list is initialized.</postcondition>
                static RecordList()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'postcondition' is not supported on static constructor 'RecordList', only on methods, constructors, properties and indexers")).ConfigureAwait(false);
    }

    // Only CSV2000 is reported: a nothrow tag on a member that doesn't support it is not checked for CSV2008, CSV2009 or CSV2010.
    [Test]
    public async Task TestReportsOnlyNotSupportedForNoThrowOnStaticConstructor()
    {
        const string Source = """
            namespace Sample;

            public class RecordList
            {
                /// <exception cref="System.InvalidOperationException">The list is closed.</exception>
                /// <{|#0:nothrow|} reason="none">The constructor does not throw.</nothrow>
                /// <{|#1:nothrow|}/>
                static RecordList()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'nothrow' is not supported on static constructor 'RecordList', only on methods, constructors, properties and indexers"),
            AnalyzerVerifier.Diagnostic(Id, 1, "Tag 'nothrow' is not supported on static constructor 'RecordList', only on methods, constructors, properties and indexers")).ConfigureAwait(false);
    }

    [TestCase("public RecordList(int count) { }")]
    [TestCase("public int Count { get; set; }")]
    [TestCase("public int Size => 0;")]
    [TestCase("public int this[int index] => index;")]
    [TestCase("public abstract class Item(int count);")]
    [TestCase("public class Node();")]
    [TestCase("public struct Point(int x);")]
    [TestCase("public record Pair(int First, int Second);")]
    [TestCase("public record struct Range(int Start, int End);")]
    public async Task TestIgnoresSupportedMember(string member)
    {
        string Source = $$"""
            namespace Sample;

            public class RecordList
            {
                /// <precondition condition="true" cref="System.ArgumentException">The arguments are valid.</precondition>
                /// <postcondition condition="true">The result is valid.</postcondition>
                /// <nothrow/>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // The primary constructor of a partial type is documented by the comments of every part of the type.
    [Test]
    public async Task TestIgnoresPartOfTypeWithPrimaryConstructor()
    {
        const string Source = """
            namespace Sample;

            /// <precondition condition="true" cref="System.ArgumentException">The arguments are valid.</precondition>
            public partial class RecordList
            {
            }

            public partial class RecordList(int count)
            {
                public int Count => count;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("~RecordList() { }", "finalizer", "RecordList")]
    [TestCase("public static RecordList operator +(RecordList a, RecordList b) => a;", "operator", "+")]
    [TestCase("public static implicit operator int(RecordList list) => 0;", "conversion operator", "int")]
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
                /// <{|#0:precondition|} condition="true" cref="System.ArgumentException">The arguments are valid.</precondition>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Tag 'precondition' is not supported on {kind} '{name}', only on methods, constructors, properties and indexers")).ConfigureAwait(false);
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
                /// <{|#0:precondition|} condition="true" cref="System.ArgumentException">The arguments are valid.</precondition>
                {{declaration}}
                {
                    {{member}}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Tag 'precondition' is not supported on extension block '{name}', only on methods, constructors, properties and indexers")).ConfigureAwait(false);
    }

    // An __arglist receiver is invalid (CS1669), and is a parameter without a type.
    [Test]
    public async Task TestReportsPreconditionOnExtensionBlockWithArglistReceiver()
    {
        const string Source = """
            namespace Sample;

            public static class Extensions
            {
                /// <{|#0:precondition|} condition="true" cref="System.ArgumentException">The arguments are valid.</precondition>
                extension({|#1:__arglist|})
                {
                    public static int Zero => 0;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'precondition' is not supported on extension block '', only on methods, constructors, properties and indexers"),
            DiagnosticResult.CompilerError("CS1669").WithLocation(1)).ConfigureAwait(false);
    }

    // A property outside a type is invalid (CS0116), and has no type where the conditions of its accessors could be bound.
    [Test]
    public async Task TestReportsPreconditionOnPropertyOutsideType()
    {
        const string Source = """
            namespace Sample;

            /// <{|#0:precondition|} condition="true" cref="System.ArgumentException">The arguments are valid.</precondition>
            public int {|#1:Count|} { get; set; }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'precondition' is not supported on property 'Count', only on methods, constructors, properties and indexers"),
            DiagnosticResult.CompilerError("CS0116").WithLocation(1)).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPreconditionOnIndexerOutsideType()
    {
        const string Source = """
            namespace Sample;

            /// <{|#0:precondition|} condition="true" cref="System.ArgumentException">The arguments are valid.</precondition>
            public int {|#1:this|}[int index] => index;
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'precondition' is not supported on indexer 'this', only on methods, constructors, properties and indexers"),
            DiagnosticResult.CompilerError("CS0116").WithLocation(1)).ConfigureAwait(false);
    }

    // A tag with a prefix is not a contract tag, even if its local name is the name of one.
    [Test]
    public async Task TestIgnoresPrefixedTagOnField()
    {
        const string Source = """
            namespace Sample;

            public class Records
            {
                /// <x:precondition condition="true" cref="System.ArgumentException">The arguments are valid.</x:precondition>
                public int Count;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPreconditionOnEnumMember()
    {
        const string Source = """
            namespace Sample;

            /// <summary>The kinds of records.</summary>
            public enum Kind
            {
                /// <{|#0:precondition|} condition="true" cref="System.ArgumentException">The arguments are valid.</precondition>
                First,
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'precondition' is not supported on enum member 'First', only on methods, constructors, properties and indexers")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresMethod()
    {
        const string Source = """
            namespace Sample;

            public static class Records
            {
                /// <precondition condition="count >= 0" cref="System.ArgumentOutOfRangeException">The count must not be negative.</precondition>
                public static void ReadRecords(int count)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }
}
