extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using UnthrownExceptionAnalyzer = Analyzers::CSharpV.Analyzers.UnthrownExceptionAnalyzer;

[TestFixture]
internal sealed class UnthrownExceptionImplicitCallTests
{
    private const string Id = "CSV1002";
    private const string Throw = "throw new System.IO.IOException()";

    [TestCase(Throw, "1", "this")]
    [TestCase("1", Throw, "this")]
    [TestCase("1", "1", Throw)]
    public async Task TestIgnoresListPatternMemberThatThrows(string count, string item, string slice)
    {
        string Source = $$"""
            namespace Sample;

            public class Items
            {
                private int Count => {{count}};

                private int this[int index] => {{item}};

                private Items Slice(int start, int length) => {{slice}};

                /// <summary>Checks the first item.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static bool Run(Items items) => items is [1, .. var Rest];
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("1", "[1, .. var Rest]")]
    [TestCase(Throw, "[1, ..]")]
    public async Task TestReportsListPatternThatDoesNotThrow(string slice, string pattern)
    {
        string Source = $$"""
            namespace Sample;

            public class Items
            {
                private int Count => 1;

                private int this[int index] => 1;

                private int Slice(int start, int length) => {{slice}};

                /// <summary>Checks the first item.</summary>
                /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
                public static bool Run(Items items) => items is {{pattern}};
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Run' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    [TestCase("System.Collections.Generic.IEnumerable<int> items", "int[] Copy = [.. items];")]
    [TestCase("int[] items", "System.Numerics.BigInteger[] Copy = [.. items];")]
    [TestCase("(System.Numerics.BigInteger, int) pair", "_ = pair == pair;")]
    [TestCase("(int, (int, System.Numerics.BigInteger)) pair", "_ = pair != pair;")]
    [TestCase("(int, int) pair, (System.Numerics.BigInteger, int) other", "_ = pair == other;")]
    [TestCase("(System.Numerics.BigInteger, int) pair, (int, int) other", "_ = pair == other;")]
    [TestCase("(System.Numerics.BigInteger?, int) pair", "_ = pair == pair;")]
    [TestCase("(dynamic, int) pair", "_ = pair == pair;")]
    public async Task TestIgnoresImplicitCall(string parameters, string statement)
    {
        string Source = $$"""
            namespace Sample;

            public static class Calls
            {
                /// <summary>Runs a statement.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static void Run({{parameters}})
                {
                    {{statement}}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("(Id, int) pair, (int, int) other", "pair == other")]
    [TestCase("(int, int) pair, (Id, int) other", "pair == other")]
    [TestCase("Id id, (int, int) other", "(id, 1) == other")]
    public async Task TestIgnoresConversionOfTupleElement(string parameters, string comparison)
    {
        string Source = $$"""
            namespace Sample;

            public readonly struct Id
            {
                public static implicit operator int(Id id) => throw new System.IO.IOException();
            }

            public static class Calls
            {
                /// <summary>Compares two tuples.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static bool Run({{parameters}}) => {{comparison}};
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("int[] items", "int[] Copy = [.. items];")]
    [TestCase("(int, (string, bool)) pair", "_ = pair == pair;")]
    [TestCase("(int?, System.DayOfWeek) pair", "_ = pair != pair;")]
    [TestCase("(decimal, float, double, object) pair", "_ = pair == pair;")]
    [TestCase("(int, int)? pair", "_ = pair == pair;")]
    [TestCase("string text", "_ = (text, 1) == (null, 1);")]
    public async Task TestReportsOperationThatCallsNothing(string parameters, string statement)
    {
        string Source = $$"""
            namespace Sample;

            public static class Calls
            {
                /// <summary>Runs a statement.</summary>
                /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
                public static void Run({{parameters}})
                {
                    {{statement}}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Run' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    [TestCase("IndexOutOfRangeException", "int index", "_ = buffer[index];")]
    [TestCase("IndexOutOfRangeException", "int index", "buffer[index] = 1;")]
    [TestCase("IndexOutOfRangeException", "System.Index index", "_ = buffer[index];")]
    [TestCase("ArgumentOutOfRangeException", "System.Range range", "_ = buffer[range];")]
    public async Task TestIgnoresInlineArrayAccess(string exception, string parameter, string statement)
    {
        string Source = $$"""
            namespace Sample;

            [System.Runtime.CompilerServices.InlineArray(4)]
            public struct Buffer
            {
                private int First;
            }

            public static class Operations
            {
                /// <summary>Runs a statement.</summary>
                /// <exception cref="System.{{exception}}">The index is invalid.</exception>
                public static void Run(Buffer buffer, {{parameter}})
                {
                    {{statement}}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("IndexOutOfRangeException", "System.Range range", "_ = buffer[range];")]
    [TestCase("ArgumentOutOfRangeException", "int index", "_ = buffer[index];")]
    [TestCase("IndexOutOfRangeException", "int index", "_ = buffer[3];")]
    public async Task TestReportsInlineArrayAccessThatDoesNotThrow(string exception, string parameter, string statement)
    {
        string Source = $$"""
            namespace Sample;

            [System.Runtime.CompilerServices.InlineArray(4)]
            public struct Buffer
            {
                private int First;
            }

            public static class Operations
            {
                /// <summary>Runs a statement.</summary>
                /// <exception {|#0:cref="System.{{exception}}"|}>The index is invalid.</exception>
                public static void Run(Buffer buffer, {{parameter}})
                {
                    {{statement}}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Method 'Run' documents '{exception}', which it cannot throw")).ConfigureAwait(false);
    }
}
