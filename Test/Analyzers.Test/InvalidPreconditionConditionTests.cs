extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class InvalidPreconditionConditionTests
{
    private const string Id = "CSV2004";

    [Test]
    public async Task TestReportsInvalidExpression()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <precondition {|#0:condition="x is whatever"|} cref="System.ArgumentNullException">x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition 'x is whatever' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsSideEffect()
    {
        const string Source = """
            namespace Sample;

            public static class Records
            {
                /// <precondition {|#0:condition="count++ > 0"|} cref="System.ArgumentOutOfRangeException">The count must be positive.</precondition>
                public static void ReadRecords(int count)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition 'count++ > 0' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsEmptyCondition()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <precondition {|#0:condition=""|} cref="System.ArgumentNullException">x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition '' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPrivateMember()
    {
        const string Source = """
            namespace Sample;

            public class Records
            {
                private int Limit = 10;

                /// <precondition {|#0:condition="count <= Limit"|} cref="System.ArgumentOutOfRangeException">The count must not exceed the limit.</precondition>
                public void ReadRecords(int count)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition 'count <= Limit' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresValidCondition()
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

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresStandardCompiler()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <precondition condition="x is whatever" cref="System.ArgumentNullException">x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsInvalidExpressionOnAbstractMethod()
    {
        const string Source = """
            namespace Sample;

            public abstract class Checks
            {
                /// <precondition {|#0:condition="x is whatever"|} cref="System.ArgumentNullException">x must not be null.</precondition>
                public abstract void Check(string x);
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition 'x is whatever' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresValidConditionOnInterfaceMethod()
    {
        const string Source = """
            namespace Sample;

            public interface IRecords
            {
                int Limit { get; }

                /// <precondition condition="count <= Limit" cref="System.ArgumentOutOfRangeException">The count must not exceed the limit.</precondition>
                void ReadRecords(int count);
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresValidConditionOnPartialMethod()
    {
        const string Source = """
            namespace Sample;

            public partial class Records
            {
                /// <precondition condition="count >= 0" cref="System.ArgumentOutOfRangeException">The count must not be negative.</precondition>
                public partial void ReadRecords(int count);
            }

            public partial class Records
            {
                public partial void ReadRecords(int count)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsOutParameter()
    {
        const string Source = """
            namespace Sample;

            public static class Records
            {
                /// <precondition {|#0:condition="count >= 0"|} cref="System.ArgumentOutOfRangeException">The count must not be negative.</precondition>
                public static void ReadRecords(out int count)
                {
                    count = 0;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition 'count >= 0' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsBase()
    {
        const string Source = """
            namespace Sample;

            public class Records
            {
                /// <precondition {|#0:condition="base.Equals(other)"|} cref="System.ArgumentException">The records must be equal.</precondition>
                public void Compare(object other)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition 'base.Equals(other)' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsProtectedMemberThroughParameter()
    {
        const string Source = """
            namespace Sample;

            public class Records
            {
                protected int Limit { get; }

                /// <precondition {|#0:condition="other.Limit > 0"|} cref="System.ArgumentException">The limit must be positive.</precondition>
                protected void Compare(Records other)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition 'other.Limit > 0' is not a valid condition")).ConfigureAwait(false);
    }

    [TestCase("(other.Limit > 0)")]
    [TestCase("((other.Limit > 0))")]
    [TestCase("checked(other.Limit > 0)")]
    public async Task TestReportsWrappedProtectedMemberThroughParameter(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public class Records
            {
                protected int Limit { get; }

                /// <precondition {|#0:condition="{{condition}}"|} cref="System.ArgumentException">The limit must be positive.</precondition>
                protected void Compare(Records other)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Precondition '{condition}' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresProtectedMemberThroughThis()
    {
        const string Source = """
            namespace Sample;

            public class Records
            {
                protected int Limit { get; }

                /// <precondition condition="count <= Limit" cref="System.ArgumentOutOfRangeException">The count must not exceed the limit.</precondition>
                protected void ReadRecords(int count)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresParameterNamedResult()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <precondition condition="result.Length + @result.Length > 0" cref="System.ArgumentException">The text is not empty.</precondition>
                public static int Parse(string result) => result.Length;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresVariableNamedResult()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <precondition condition="items.Length is int result" cref="System.ArgumentException">The length is an integer.</precondition>
                public static void Check(int[] items)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [TestCase("(count = 1) > 0")]
    [TestCase("++count > 0")]
    [TestCase("--count > 0")]
    [TestCase("count-- > 0")]
    [TestCase("count > 0 ? true : throw new System.ArgumentException()")]
    [TestCase("int.TryParse(text, out int parsed)")]
    [TestCase("System.Threading.Interlocked.Increment(ref count) > 0")]
    [TestCase("nameof(written).Length > 0")]
    [TestCase("items is Hidden")]
    [TestCase("items is Hidden[]")]
    [TestCase("items is System.Collections.Generic.List<Hidden>")]
    [TestCase("IsPositive(count)")]
    [TestCase("System.Array.Empty<Hidden>().Length == count")]
    public async Task TestReportsInvalidConditionOfPublicMethod(string condition)
    {
        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            CreatePublicMethodSource($"{{|#0:condition=\"{condition}\"|}}"),
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Precondition '{condition}' is not a valid condition")).ConfigureAwait(false);
    }

    [TestCase("text is string")]
    [TestCase("value is T")]
    [TestCase("items is System.Collections.Generic.List<string>")]
    [TestCase("System.Tuple.Create(new { Value = count }).Item1.Value > 0")]
    public async Task TestIgnoresValidConditionOfPublicMethod(string condition)
        => await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(CreatePublicMethodSource($"condition=\"{condition}\""), isCSharpV: true).ConfigureAwait(false);

    [Test]
    public async Task TestReportsInaccessiblePointerType()
    {
        const string Source = """
            namespace Sample;

            internal struct Hidden
            {
            }

            public static unsafe class Checks
            {
                /// <precondition {|#0:condition="(Hidden*)pointer != null"|} cref="System.ArgumentNullException">The pointer must not be null.</precondition>
                public static void Check(void* pointer)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition '(Hidden*)pointer != null' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresAccessiblePointerType()
    {
        const string Source = """
            namespace Sample;

            public static unsafe class Checks
            {
                /// <precondition condition="(int*)pointer != null" cref="System.ArgumentNullException">The pointer must not be null.</precondition>
                public static void Check(void* pointer)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    // Each condition makes the compiler report a warning, not an error: CS0219, CS1718, CS0618 and CS8602.
    [TestCase("true")]
    [TestCase("count == count")]
    [TestCase("Limit > count")]
    [TestCase("name.Length > 0")]
    public async Task TestIgnoresConditionWithCompilerWarning(string condition)
    {
        string Source = $$"""
            #nullable enable

            namespace Sample;

            public static class Records
            {
                [System.Obsolete("Use another limit.")]
                public static int Limit => 10;

                /// <precondition condition="{{condition}}" cref="System.ArgumentException">The arguments must be valid.</precondition>
                public static void ReadRecords(int count, string? name)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    private static string CreatePublicMethodSource(string conditionAttribute) => $$"""
        namespace Sample;

        internal class Hidden
        {
        }

        public static class Checks
        {
            /// <precondition {{conditionAttribute}} cref="System.ArgumentException">The arguments are valid.</precondition>
            public static void Check<T>(int count, string text, object items, T value, out int written)
            {
                written = 0;
            }

            private static bool IsPositive(int value) => value > 0;
        }
        """;
}
