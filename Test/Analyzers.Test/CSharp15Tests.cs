#if ROSLYN_5_12
extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;
using UndocumentedExceptionAnalyzer = Analyzers::CSharpV.Analyzers.UndocumentedExceptionAnalyzer;
using UnthrownExceptionAnalyzer = Analyzers::CSharpV.Analyzers.UnthrownExceptionAnalyzer;

[TestFixture]
internal sealed class CSharp15Tests
{
    private const string InvalidConditionId = "CSV2004";
    private const string UndocumentedId = "CSV1001";
    private const string UnthrownId = "CSV1002";
    private const string Throw = "throw new System.IO.IOException()";

    // A collection whose constructor has a parameter, for the arguments of a collection expression.
    private const string ItemCollection = """
        namespace Sample;

        public class ItemCollection : System.Collections.Generic.List<int>
        {
            public ItemCollection(int capacity)
                : base(capacity)
            {
            }

            public static bool IsFilled(ItemCollection items) => items.Count > 0;
        }
        """;

    [TestCase(Throw, "1", "[with(Read()), 1]")]
    [TestCase("Count = 0", Throw, "[with(Read()), 1]")]
    [TestCase("Count = 0", Throw, "new Items(unsafe(Read()))")]
    public async Task TestIgnoresThrownException(string constructor, string read, string expression)
        => await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(CreateItemsSource("cref=\"System.IO.IOException\"", constructor, read, expression), ItemCollection, LanguageVersion.Preview, isCSharpV: false).ConfigureAwait(false);

    [TestCase("[with(Read()), 1]")]
    [TestCase("new Items(unsafe(Read()))")]
    public async Task TestReportsExceptionNothingThrows(string expression)
    {
        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            CreateItemsSource("{|#0:cref=\"System.IO.IOException\"|}", "Count = 0", "1", expression),
            ItemCollection,
            LanguageVersion.Preview,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(UnthrownId, 0, "Method 'Run' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    [TestCase("ItemCollection Items = [with(count ?? {|#0:throw new System.IO.IOException()|}), 1];")]
    [TestCase("int Count = unsafe(count ?? {|#0:throw new System.IO.IOException()|});")]
    public async Task TestReportsUndocumentedThrow(string statement)
    {
        string Source = $$"""
            namespace Sample;

            public static class Calls
            {
                /// <summary>Runs a statement.</summary>
                public static void Run(int? count)
                {
                    {{statement}}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            ItemCollection,
            LanguageVersion.Preview,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(UndocumentedId, 0, "Method 'Run' may throw 'IOException', which is not documented")).ConfigureAwait(false);
    }

    [TestCase("ItemCollection.IsFilled([with(count++), 1])")]
    [TestCase("unsafe(count++) > 0")]
    public async Task TestReportsSideEffectInCondition(string condition)
    {
        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            CreateConditionSource($"{{|#0:condition=\"{condition}\"|}}"),
            ItemCollection,
            LanguageVersion.Preview,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(InvalidConditionId, 0, $"Precondition '{condition}' is not a valid condition")).ConfigureAwait(false);
    }

    [TestCase("ItemCollection.IsFilled([with(count), 1])")]
    [TestCase("unsafe(count) > 0")]
    public async Task TestIgnoresValidCondition(string condition)
        => await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(CreateConditionSource($"condition=\"{condition}\""), ItemCollection, LanguageVersion.Preview, isCSharpV: true).ConfigureAwait(false);

    // The collection is a structure, because the constructor of a class calls the constructor of object, which is not in the contract catalog and is treated as able to throw.
    private static string CreateItemsSource(string cref, string constructor, string read, string expression) => $$"""
        namespace Sample;

        public struct Items : System.Collections.IEnumerable
        {
            private int Count;

            private Items(int count) => {{constructor}};

            public void Add(int item)
            {
            }

            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => new int[Count].GetEnumerator();

            private static int Read() => {{read}};

            /// <summary>Creates a collection.</summary>
            /// <exception {{cref}}>The file is invalid.</exception>
            public static Items Run() => {{expression}};
        }
        """;

    private static string CreateConditionSource(string condition) => $$"""
        namespace Sample;

        public static class Checks
        {
            /// <precondition {{condition}} cref="System.ArgumentException">The count is valid.</precondition>
            public static void Check(int count)
            {
            }
        }
        """;
}
#endif
