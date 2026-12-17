extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class InvalidPostconditionConditionTests
{
    private const string Id = "CSV2006";

    [Test]
    public async Task TestReportsInvalidExpression()
    {
        const string Source = """
            namespace Sample;

            public static class Names
            {
                /// <postcondition {|#0:condition="result is whatever"|}>result must not be null.</postcondition>
                public static string Get() => string.Empty;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition 'result is whatever' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsResultOfVoidMethod()
    {
        const string Source = """
            namespace Sample;

            public static class Names
            {
                /// <postcondition {|#0:condition="result is not null"|}>The result is not null.</postcondition>
                public static void Clear()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition 'result is not null' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresValidCondition()
    {
        const string Source = """
            namespace Sample;

            public static class Names
            {
                /// <postcondition condition="result.Length >= 0">The result is not null.</postcondition>
                public static string Get() => string.Empty;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresResultOfTask()
    {
        const string Source = """
            using System.Threading.Tasks;

            namespace Sample;

            public static class Names
            {
                /// <postcondition condition="result.Length >= 0">The result is not null.</postcondition>
                public static Task<string> GetAsync() => Task.FromResult(string.Empty);
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresResultOfTaskWithoutValueTask()
    {
        // .NET Standard 2.0 has no ValueTask type, so the return type can only be compared with Task.
        const string Source = """
            using System.Threading.Tasks;

            namespace Sample;

            public static class Names
            {
                /// <postcondition condition="result.Length >= 0">The result is not null.</postcondition>
                public static Task<string> GetAsync() => Task.FromResult(string.Empty);
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, ReferenceAssemblies.NetStandard.NetStandard20, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresOutParameter()
    {
        const string Source = """
            namespace Sample;

            public static class Records
            {
                /// <postcondition condition="count >= 0">The count is not negative.</postcondition>
                public static void ReadRecords(out int count)
                {
                    count = 0;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    // The fields of an out parameter are assigned when the postcondition is checked.
    [TestCase("line.Start.X >= 0")]
    [TestCase("line.End >= 0")]
    public async Task TestIgnoresFieldOfOutParameter(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public struct Point
            {
                public int X;
            }

            public struct Line
            {
                public Point Start;
                public int End;
            }

            public static class Lines
            {
                /// <postcondition condition="{{condition}}">The line is valid.</postcondition>
                public static void Read(out Line line)
                {
                    line = default;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    // A variable declared in the condition is not assigned on the path where its pattern does not match.
    [TestCase("other is Point p || p.X > 0")]
    [TestCase("other is Point p || Check(p.X)")]
    public async Task TestReportsUnassignedFieldOfPatternVariable(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public struct Point
            {
                public int X;
            }

            public static class Points
            {
                /// <summary>Checks a coordinate.</summary>
                /// <param name="x">The coordinate.</param>
                /// <returns><see langword="true"/>.</returns>
                public static bool Check(int x) => true;

                /// <postcondition {|#0:condition="{{condition}}"|}>The point is valid.</postcondition>
                public static int Get(object other) => 0;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Postcondition '{condition}' is not a valid condition")).ConfigureAwait(false);
    }

    // A task without a value has no result, like a void method.
    [TestCase("System.Threading.Tasks.Task", "System.Threading.Tasks.Task.CompletedTask")]
    [TestCase("System.Threading.Tasks.ValueTask", "default")]
    public async Task TestReportsResultOfTaskWithoutValue(string returnType, string returnValue)
    {
        string Source = $$"""
            namespace Sample;

            public static class Names
            {
                /// <postcondition {|#0:condition="result is not null"|}>The result is not null.</postcondition>
                public static {{returnType}} ClearAsync() => {{returnValue}};
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition 'result is not null' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsResultShadowingParameter()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <postcondition {|#0:condition="result.Length > 0"|}>The text is not empty.</postcondition>
                public static int Parse(string result) => result.Length;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition 'result.Length > 0' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresEscapedParameterNamedResult()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <postcondition condition="@result.Length > 0">The text is not empty.</postcondition>
                public static int Parse(string result) => result.Length;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresResultAsCondition()
    {
        const string Source = """
            namespace Sample;

            public static class States
            {
                /// <postcondition condition="result">The state is ready.</postcondition>
                public static bool IsReady() => true;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresMemberNamedResult()
    {
        const string Source = """
            namespace Sample;

            public class Counter
            {
                public string result = string.Empty;

                /// <postcondition condition="@result.Length >= result">The count does not exceed the length of the text.</postcondition>
                public int Count() => 0;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsEscapedPrivateMember()
    {
        const string Source = """
            namespace Sample;

            public class Counter
            {
                private string result = string.Empty;

                /// <postcondition {|#0:condition="@result.Length >= 0"|}>The text is not null.</postcondition>
                public int Count() => result.Length;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition '@result.Length >= 0' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresMemberAccessNamedResult()
    {
        const string Source = """
            namespace Sample;

            public class Box
            {
                public int result;
            }

            public static class Boxes
            {
                /// <postcondition condition="box.result == result">The content of the box is returned.</postcondition>
                /// <postcondition condition="box?.result == result">The content of the box is returned.</postcondition>
                public static int Open(Box box) => box.result;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresNamedArgumentResult()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <postcondition condition="IsValid(result: result)">The number is valid.</postcondition>
                public static int Get() => 0;

                public static bool IsValid(int result) => result >= 0;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresPropertyPatternResult()
    {
        const string Source = """
            namespace Sample;

            public class Box
            {
                public int result;
            }

            public static class Boxes
            {
                /// <postcondition condition="result is { result: 0 }">The box is empty.</postcondition>
                public static Box Create() => new Box();
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresExtendedPropertyPatternResult()
    {
        const string Source = """
            namespace Sample;

            public class Box
            {
                public string result = string.Empty;
            }

            public static class Boxes
            {
                /// <postcondition condition="result is { result.Length: 0 }">The box is empty.</postcondition>
                public static Box Create() => new Box();
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresAliasNamedResult()
    {
        const string Source = """
            using result = System;

            namespace Sample;

            public static class Names
            {
                /// <postcondition condition="!result::String.IsNullOrEmpty(result)">The name is not empty.</postcondition>
                public static string Get() => "name";
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresTypePositionResult()
    {
        const string Source = """
            namespace Sample;

            public static class Factory
            {
                /// <postcondition condition="result is result">The instance is a result.</postcondition>
                /// <postcondition condition="result.GetType() == typeof(result)">The instance is a result.</postcondition>
                /// <postcondition condition="(result)result != default(result)">The instance is not null.</postcondition>
                /// <postcondition condition="typeof(result.Inner) != null">The inner type exists.</postcondition>
                public static object Create() => new result();

                public sealed class result
                {
                    public sealed class Inner
                    {
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresAnonymousTypeMemberResult()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <postcondition condition="new { result = result }.result == result">The number is returned.</postcondition>
                public static int Get() => 0;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    // The return value has no name, as field in a property accessor: it gives no name to a tuple element or to a member of an anonymous type.
    [TestCase("new { result } != null")]
    [TestCase("(result, 1).result == result")]
    public async Task TestReportsInferredNameOfResult(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public static class Numbers
            {
                /// <postcondition {|#0:condition="{{condition}}"|}>The number is returned.</postcondition>
                public static int Get() => 0;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Postcondition '{condition}' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresTupleElementResult()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <postcondition condition="(result, 1).Item1 == result">The number is returned.</postcondition>
                public static int Get() => 0;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresTypeNamedResult()
    {
        const string Source = """
            namespace Sample;

            public static class Factory
            {
                /// <postcondition condition="result.GetType() == typeof(Factory.result)">The instance is a result.</postcondition>
                public static object Create() => new result();

                public sealed class result
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresLambdaParameterNamedResult()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <postcondition condition="System.Linq.Enumerable.All(items, @result => result >= @result)">The maximum is not less than any item.</postcondition>
                public static int Max(int[] items) => System.Linq.Enumerable.Max(items);
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsLambdaParameterNamedResult()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <postcondition {|#0:condition="System.Linq.Enumerable.All(items, result => result >= 0)"|}>The items are not negative.</postcondition>
                public static int Max(int[] items) => System.Linq.Enumerable.Max(items);
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition 'System.Linq.Enumerable.All(items, result => result >= 0)' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPatternVariableNamedResult()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <postcondition {|#0:condition="items.Length is int result"|}>The length is an integer.</postcondition>
                public static int Max(int[] items) => System.Linq.Enumerable.Max(items);
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition 'items.Length is int result' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsRangeVariableNamedResult()
    {
        const string Source = """
            using System.Linq;

            namespace Sample;

            public static class Numbers
            {
                /// <postcondition {|#0:condition="(from result in items select @result).Any()"|}>There are items.</postcondition>
                public static int Max(int[] items) => items.Max();
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition '(from result in items select @result).Any()' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresEscapedVariablesNamedResult()
    {
        const string Source = """
            using System.Linq;

            namespace Sample;

            public static class Numbers
            {
                /// <postcondition condition="items.Length is int @result">The length is an integer.</postcondition>
                /// <postcondition condition="(from @result in items select @result).Any()">There are items.</postcondition>
                public static int Max(int[] items) => items.Max();
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [TestCase("items.Length is int old")]
    [TestCase("System.Linq.Enumerable.All(items, old => @old >= 0)")]
    [TestCase("(from old in items select @old).Any()")]
    public async Task TestReportsVariableNamedOld(string condition)
    {
        string Source = $$"""
            using System.Linq;

            namespace Sample;

            public static class Numbers
            {
                /// <postcondition {|#0:condition="{{condition}}"|}>The items are valid.</postcondition>
                public static int Max(int[] items) => items.Max();
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Postcondition '{condition}' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresEscapedNamesOld()
    {
        const string Source = """
            using System.Linq;

            namespace Sample;

            public static class Numbers
            {
                /// <postcondition condition="items.Length is int @old">The length is an integer.</postcondition>
                /// <postcondition condition="(from @old in items select @old).Any()">There are items.</postcondition>
                public static int Max(int[] items) => items.Max();

                /// <postcondition condition="result >= @old">The maximum is not less than the old maximum.</postcondition>
                public static int Max(int[] items, int @old) => System.Math.Max(items.Max(), @old);
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsResultOfVoidMethodWithParameter()
    {
        const string Source = """
            namespace Sample;

            public static class Names
            {
                /// <postcondition {|#0:condition="result is not null"|}>The text is not null.</postcondition>
                public static void Clear(string result)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition 'result is not null' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresEscapedParameterOfVoidMethod()
    {
        const string Source = """
            namespace Sample;

            public static class Names
            {
                /// <postcondition condition="@result is not null">The text is not null.</postcondition>
                public static void Clear(string result)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsNameOfResultOfVoidMethodWithParameter()
    {
        const string Source = """
            namespace Sample;

            public static class Names
            {
                /// <postcondition {|#0:condition="nameof(result).Length > 0"|}>The name is not empty.</postcondition>
                public static void Clear(string result)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition 'nameof(result).Length > 0' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresNameOfEscapedParameterOfVoidMethod()
    {
        const string Source = """
            namespace Sample;

            public static class Names
            {
                /// <postcondition condition="nameof(@result).Length > 0">The name is not empty.</postcondition>
                public static void Clear(string result)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsNameOfResult()
    {
        const string Source = """
            namespace Sample;

            public static class Names
            {
                /// <postcondition {|#0:condition="nameof(result).Length > 0"|}>The name is not empty.</postcondition>
                public static string Get() => string.Empty;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition 'nameof(result).Length > 0' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsNameOfResultShadowingParameter()
    {
        const string Source = """
            namespace Sample;

            public static class Names
            {
                /// <postcondition {|#0:condition="nameof(result).Length > 0"|}>The name is not empty.</postcondition>
                public static string Get(string result) => result;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition 'nameof(result).Length > 0' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsNameOfResultMember()
    {
        const string Source = """
            namespace Sample;

            public static class Names
            {
                /// <postcondition {|#0:condition="nameof(result.Length).Length > 0"|}>The name is not empty.</postcondition>
                public static string Get() => string.Empty;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition 'nameof(result.Length).Length > 0' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresNameOfMethodWithResult()
    {
        const string Source = """
            namespace Sample;

            public static class Names
            {
                /// <postcondition condition="nameof(result)">The name is valid.</postcondition>
                public static string Get() => string.Empty;

                public static bool nameof(string value) => value is not null;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [TestCase("(from x in items let result = x select @result).Any()")]
    [TestCase("(from x in items join result in items on x equals @result select x).Any()")]
    [TestCase("(from x in items join y in items on x equals y into result select x).Any()")]
    [TestCase("(from x in items select x into result select @result).Any()")]
    public async Task TestReportsQueryVariableNamedResult(string condition)
    {
        string Source = $$"""
            using System.Linq;

            namespace Sample;

            public static class Numbers
            {
                /// <postcondition {|#0:condition="{{condition}}"|}>There are items.</postcondition>
                public static int Max(int[] items) => items.Max();
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Postcondition '{condition}' is not a valid condition")).ConfigureAwait(false);
    }

    [TestCase("System.Threading.Tasks.ValueTask<string>", "new(string.Empty)", "result.Length >= 0")]
    [TestCase("System.Collections.Generic.List<int>", "new()", "result.Count >= 0")]
    public async Task TestIgnoresResultOfGenericType(string returnType, string returnValue, string condition)
    {
        string Source = $$"""
            namespace Sample;

            public static class Values
            {
                /// <postcondition condition="{{condition}}">The result is valid.</postcondition>
                public static {{returnType}} Get() => {{returnValue}};
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    // A postcondition of a constructor describes the created object, and can use this.
    [TestCase("Count == count")]
    [TestCase("this.Count >= 0")]
    [TestCase("IsValid()")]
    public async Task TestIgnoresValidConditionOnConstructor(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public class Records
            {
                /// <postcondition condition="{{condition}}">The records are valid.</postcondition>
                public Records(int count)
                {
                    Count = count;
                }

                public int Count { get; }

                public bool IsValid() => true;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    // A constructor has no return value.
    [TestCase("public Records(int count) { }")]
    [TestCase("public Records(int result) { }")]
    public async Task TestReportsResultInConstructor(string constructor)
    {
        string Source = $$"""
            namespace Sample;

            public class Records
            {
                /// <postcondition {|#0:condition="result is not null"|}>The records are valid.</postcondition>
                {{constructor}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition 'result is not null' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresValidConditionOnPrimaryConstructor()
    {
        const string Source = """
            namespace Sample;

            /// <postcondition condition="Size == count">The size is the count.</postcondition>
            public class Records(int count)
            {
                public int Size => count;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsResultInPrimaryConstructor()
    {
        const string Source = """
            namespace Sample;

            /// <postcondition {|#0:condition="result is not null"|}>The records are valid.</postcondition>
            public class Records(int count)
            {
                public int Size => count;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition 'result is not null' is not a valid condition")).ConfigureAwait(false);
    }

    // The return value of a get accessor has the type of its property or indexer.
    [TestCase("public int Count { get; set; }", "result >= 0", "get")]
    [TestCase("public int Count => 0;", "result >= 0", "")]
    [TestCase("public string Name { get; } = string.Empty;", "result.Length >= 0", "")]
    [TestCase("public int this[int index] { get => index; set { } }", "result >= index", "get")]
    [TestCase("public static int Total { get; set; }", "result >= 0", "get")]
    [TestCase("public System.Threading.Tasks.Task<int> Pending => System.Threading.Tasks.Task.FromResult(0);", "result >= 0", "")]
    [TestCase("public ref int First => ref Values[0];", "result >= 0", "")]
    [TestCase("public int Count { get; set; }", "Count == value", "set")]
    [TestCase("public int this[int index] { get => index; set { } }", "this[index] == value", "set")]
    public async Task TestIgnoresValidConditionOnAccessor(string member, string condition, string accessor)
    {
        string AccessorAttribute = accessor.Length > 0 ? $" accessor=\"{accessor}\"" : string.Empty;
        string Source = $$"""
            namespace Sample;

            public class Records
            {
                public int[] Values { get; } = [0];

                /// <postcondition condition="{{condition}}"{{AccessorAttribute}}>The value is valid.</postcondition>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    // A set or init accessor has no return value, and a condition without accessor attribute applies to every accessor.
    [TestCase("public int Count { get; set; }", "result >= 0", "")]
    [TestCase("public int Count { get; set; }", "result >= 0", "set")]
    [TestCase("public int Count { get; init; }", "result >= 0", "set")]
    [TestCase("public int Count { get; set; }", "value >= 0", "get")]
    [TestCase("public int Count { get; set; }", "nameof(result) is not null", "get")]
    public async Task TestReportsInvalidConditionOnAccessor(string member, string condition, string accessor)
    {
        string AccessorAttribute = accessor.Length > 0 ? $" accessor=\"{accessor}\"" : string.Empty;
        string Source = $$"""
            namespace Sample;

            public class Records
            {
                /// <postcondition {|#0:condition="{{condition}}"|}{{AccessorAttribute}}>The value is valid.</postcondition>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Postcondition '{condition}' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresValidConditionOnGenericProperty()
    {
        const string Source = """
            namespace Sample;

            public class Box<T>
                where T : class
            {
                /// <postcondition condition="result is not null" accessor="get">The value is never null.</postcondition>
                public T Value { get; set; } = default!;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresValidConditionOnExtensionProperty()
    {
        const string Source = """
            namespace Sample;

            public static class Extensions
            {
                extension(string text)
                {
                    /// <postcondition condition="result == text.Length">The size is the length of the text.</postcondition>
                    public int Size => text.Length;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }
}
