extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Globalization;
using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class SameOldValueTests
{
    private const string Id = "CSV2016";

    [TestCase("Count <= old 5", "old 5", "5")]
    [TestCase("Count <= old (1 + 2)", "old (1 + 2)", "(1 + 2)")]
    [TestCase("Count <= old MaxCount", "old MaxCount", "MaxCount")]
    [TestCase("old nameof(Count) == nameof(Count)", "old nameof(Count)", "nameof(Count)")]
    public async Task TestReportsConstant(string condition, string old, string operand)
    {
        string Source = $$"""
            namespace Sample;

            public class Counter
            {
                public const int MaxCount = 10;

                public int Count { get; private set; }

                /// <postcondition {|#0:condition="{{condition}}"|}>The count is valid.</postcondition>
                public void Increment() => Count++;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"'{old}' in postcondition '{condition}' is the same as '{operand}', which is a constant")).ConfigureAwait(false);
    }

    [TestCase("Count == old Total")]
    [TestCase("Count == old Count")]
    [TestCase("Count == old (Count + MaxCount)")]
    public async Task TestIgnoresNotConstant(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public class Counter
            {
                public const int MaxCount = 10;

                public int Total;

                public int Count { get; private set; }

                /// <postcondition condition="{{condition}}">The count is valid.</postcondition>
                public void Increment() => Count++;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [TestCase("Count == old count", "old count", "count")]
    [TestCase("Count == old (count)", "old (count)", "(count)")]
    public async Task TestReportsParameterPassedByValue(string condition, string old, string operand)
    {
        string Source = $$"""
            namespace Sample;

            public class Counter
            {
                public int Count { get; private set; }

                /// <postcondition {|#0:condition="{{condition}}"|}>The count is the given count.</postcondition>
                public void Reset(int count) => Count = count;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"'{old}' in postcondition '{condition}' is the same as '{operand}', which is a parameter passed by value")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsValueParameter()
    {
        const string Condition = "Count == old value";
        const string Source = $$"""
            namespace Sample;

            public class Counter
            {
                /// <postcondition {|#0:condition="{{Condition}}"|} accessor="set">The count is the value.</postcondition>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"'old value' in postcondition '{Condition}' is the same as 'value', which is a parameter passed by value")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPrimaryConstructorParameter()
    {
        const string Condition = "Size == old size";
        const string Source = $$"""
            namespace Sample;

            /// <postcondition {|#0:condition="{{Condition}}"|}>The size is the given size.</postcondition>
            public class Box(int size)
            {
                public int Size { get; } = size;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"'old size' in postcondition '{Condition}' is the same as 'size', which is a parameter passed by value")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresPrimaryConstructorParameterInMethod()
    {
        const string Source = """
            namespace Sample;

            public class Box(int size)
            {
                /// <postcondition condition="size == old size + 1">The size is incremented.</postcondition>
                private void Grow() => size++;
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
    public async Task TestIgnoresMemberOfParameter()
    {
        const string Source = """
            using System.Collections.Generic;

            namespace Sample;

            public static class Lists
            {
                /// <postcondition condition="items.Count == old items.Count + 1">An item is added.</postcondition>
                public static void Add(List<int> items) => items.Add(0);
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [TestCase("class")]
    [TestCase("record")]
    [TestCase("record class")]
    public async Task TestReportsThisInClass(string kind)
    {
        const string Condition = "Equals(old this)";
        string Source = $$"""
            namespace Sample;

            public {{kind}} Counter
            {
                public int Count { get; private set; }

                /// <postcondition {|#0:condition="{{Condition}}"|}>The counter is the same.</postcondition>
                public void Increment() => Count++;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"'old this' in postcondition '{Condition}' is the same as 'this', which is 'this' in a class")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsThisInParentheses()
    {
        const string Condition = "Equals(old (this))";
        const string Source = $$"""
            namespace Sample;

            public class Counter
            {
                public int Count { get; private set; }

                /// <postcondition {|#0:condition="{{Condition}}"|}>The counter is the same.</postcondition>
                public void Increment() => Count++;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"'old (this)' in postcondition '{Condition}' is the same as '(this)', which is 'this' in a class")).ConfigureAwait(false);
    }

    [TestCase("struct", "Equals(old this)")]
    [TestCase("record struct", "Equals(old this)")]
    [TestCase("class", "Count == old this.Count + 1")]
    public async Task TestIgnoresThis(string kind, string condition)
    {
        string Source = $$"""
            namespace Sample;

            public {{kind}} Counter
            {
                public int Count { get; private set; }

                /// <postcondition condition="{{condition}}">The counter is valid.</postcondition>
                public void Increment() => Count++;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsIterator()
    {
        const string Condition = "Count == old Count";
        const string Source = $$"""
            using System.Collections.Generic;

            namespace Sample;

            public class Counter
            {
                public int Count { get; private set; }

                /// <postcondition {|#0:condition="{{Condition}}"|}>The count does not change.</postcondition>
                public IEnumerable<int> Enumerate()
                {
                    yield return Count++;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"'old Count' in postcondition '{Condition}' is the same as 'Count', since the postconditions of an iterator describe the state when the call returns")).ConfigureAwait(false);
    }

    [TestCase("IAsyncEnumerable<int>")]
    [TestCase("IAsyncEnumerator<int>")]
    public async Task TestReportsAsyncIterator(string returnType)
    {
        const string Condition = "Count == old Count";
        string Source = $$"""
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Sample;

            public class Counter
            {
                public int Count { get; private set; }

                /// <postcondition {|#0:condition="{{Condition}}"|}>The count does not change.</postcondition>
                public async {{returnType}} EnumerateAsync()
                {
                    await Task.Yield();
                    yield return Count++;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"'old Count' in postcondition '{Condition}' is the same as 'Count', since the postconditions of an iterator describe the state when the call returns")).ConfigureAwait(false);
    }

    [TestCase("")]
    [TestCase(" accessor=\"get\"")]
    public async Task TestReportsIteratorGetter(string accessorAttribute)
    {
        const string Condition = "Count == old Count";
        string Source = $$"""
            using System.Collections.Generic;

            namespace Sample;

            public class Counter
            {
                public int Count { get; private set; }

                /// <postcondition {|#0:condition="{{Condition}}"|}{{accessorAttribute}}>The count does not change.</postcondition>
                public IEnumerable<int> Items
                {
                    get
                    {
                        yield return Count++;
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"'old Count' in postcondition '{Condition}' is the same as 'Count', since the postconditions of an iterator describe the state when the call returns")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresIteratorGetterWithSetter()
    {
        const string Source = """
            using System.Collections.Generic;

            namespace Sample;

            public class Counter
            {
                public int Count { get; private set; }

                /// <postcondition condition="Count == old Count + 1">The count is incremented.</postcondition>
                public IEnumerable<int> Items
                {
                    get
                    {
                        yield return Count;
                    }

                    set => Count++;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPartialIterator()
    {
        const string Condition = "Count == old Count";
        const string Source = $$"""
            using System.Collections.Generic;

            namespace Sample;

            public partial class Counter
            {
                public int Count { get; private set; }

                /// <postcondition {|#0:condition="{{Condition}}"|}>The count does not change.</postcondition>
                public partial IEnumerable<int> Enumerate();

                public partial IEnumerable<int> Enumerate()
                {
                    yield return Count++;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"'old Count' in postcondition '{Condition}' is the same as 'Count', since the postconditions of an iterator describe the state when the call returns")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresSequenceWithoutYield()
    {
        const string Source = """
            using System.Collections.Generic;
            using System.Linq;

            namespace Sample;

            public class Counter
            {
                public List<int> Items { get; } = [];

                /// <postcondition condition="Items.Count == old Items.Count">The count does not change.</postcondition>
                public IEnumerable<int> Positive() => Items.Where(item => item > 0);
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsEachOperator()
    {
        const string Condition = "Count >= old 0 && Count <= old max && Count == old Count";
        const string Source = $$"""
            namespace Sample;

            public class Counter
            {
                public int Count { get; private set; }

                /// <postcondition {|#0:condition="{{Condition}}"|}>The count is in range.</postcondition>
                public void Increment(int max) => Count++;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"'old 0' in postcondition '{Condition}' is the same as '0', which is a constant"),
            AnalyzerVerifier.Diagnostic(Id, 0, $"'old max' in postcondition '{Condition}' is the same as 'max', which is a parameter passed by value")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsOperatorAfterResult()
    {
        const string Condition = "result == old 1";
        const string Source = $$"""
            namespace Sample;

            public static class Counter
            {
                /// <postcondition {|#0:condition="{{Condition}}"|}>The result is one.</postcondition>
                public static int One() => 1;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"'old 1' in postcondition '{Condition}' is the same as '1', which is a constant")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresInvalidCondition()
    {
        const string Condition = "result == old 5";
        const string Source = $$"""
            namespace Sample;

            public static class Counter
            {
                /// <postcondition {|#0:condition="{{Condition}}"|}>The result is five.</postcondition>
                public static void Five()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic("CSV2006", 0, $"Postcondition '{Condition}' is not a valid condition")).ConfigureAwait(false);
    }

    [TestCase("Count <= old 5", "old 5", "5", "qui est une constante")]
    [TestCase("Count == old count", "old count", "count", "qui est un paramètre passé par valeur")]
    [TestCase("Equals(old this)", "old this", "this", "qui est 'this' dans une classe")]
    public async Task TestFrenchMessage(string condition, string old, string operand, string reason)
    {
        string Source = $$"""
            namespace Sample;

            public class Counter
            {
                public int Count { get; private set; }

                /// <postcondition {|#0:condition="{{condition}}"|}>The count is valid.</postcondition>
                public void Reset(int count) => Count = count;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            new CultureInfo("fr-FR"),
            AnalyzerVerifier.Diagnostic(Id, 0, $"'{old}' dans la postcondition '{condition}' est identique à '{operand}', {reason}")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestFrenchMessageOfIterator()
    {
        const string Condition = "Count == old Count";
        const string Source = $$"""
            using System.Collections.Generic;

            namespace Sample;

            public class Counter
            {
                public int Count { get; private set; }

                /// <postcondition {|#0:condition="{{Condition}}"|}>The count does not change.</postcondition>
                public IEnumerable<int> Enumerate()
                {
                    yield return Count++;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            new CultureInfo("fr-FR"),
            AnalyzerVerifier.Diagnostic(Id, 0, $"'old Count' dans la postcondition '{Condition}' est identique à 'Count', car les postconditions d'un itérateur décrivent l'état au retour de l'appel")).ConfigureAwait(false);
    }
}
