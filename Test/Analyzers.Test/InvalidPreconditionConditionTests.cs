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

    // A precondition describes the state before the call, when there is no result yet.
    [Test]
    public async Task TestReportsResult()
    {
        const string Source = """
            namespace Sample;

            public static class Names
            {
                /// <precondition {|#0:condition="result.Length > 0"|} cref="System.ArgumentException">The result is not empty.</precondition>
                public static string Get() => "name";
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition 'result.Length > 0' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsInstanceMemberInStaticMethod()
    {
        const string Source = """
            namespace Sample;

            public class Counter
            {
                public int Count { get; set; }

                /// <precondition {|#0:condition="Count > 0"|} cref="System.ArgumentException">The count is positive.</precondition>
                public static void Check()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition 'Count > 0' is not a valid condition")).ConfigureAwait(false);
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
    public async Task TestIgnoresParameterNamedOld()
    {
        const string Source = """
            namespace Sample;

            public static class Records
            {
                /// <precondition condition="old >= 0 &amp;&amp; @old >= 0" cref="System.ArgumentOutOfRangeException">The old count must not be negative.</precondition>
                public static void ReadRecords(int old)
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

    [TestCase("count >= 0")]
    [TestCase("count <= Maximum")]
    [TestCase("other is null || other.Count <= count")]
    [TestCase("System.IO.File.Exists(Name)")]
    public async Task TestIgnoresValidConditionOnConstructor(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public class Records
            {
                public const int Maximum = 100;
                public const string Name = "records.txt";

                /// <precondition condition="{{condition}}" cref="System.ArgumentException">The arguments are valid.</precondition>
                public Records(int count, Records other)
                {
                    Count = count;
                }

                public int Count { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    // The object does not exist when the client checks the precondition of a constructor.
    [TestCase("this.Count >= 0")]
    [TestCase("Count >= 0")]
    [TestCase("IsValid()")]
    [TestCase("this != other")]
    public async Task TestReportsThisInConstructor(string condition)
    {
        string Source = $$"""
            namespace Sample;

            public class Records
            {
                /// <precondition {|#0:condition="{{condition}}"|} cref="System.ArgumentException">The arguments are valid.</precondition>
                public Records(int count, Records other)
                {
                    Count = count;
                }

                public int Count { get; }

                public bool IsValid() => true;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Precondition '{condition}' is not a valid condition")).ConfigureAwait(false);
    }

    // The body of a constructor follows its constructor initializer, which is kept.
    [TestCase(": base(count)")]
    [TestCase(": this()")]
    public async Task TestIgnoresConstructorWithInitializer(string initializer)
    {
        string Source = $$"""
            namespace Sample;

            public class Base(int count)
            {
                public int Count { get; } = count;
            }

            public class Records : Base
            {
                public Records() : base(0)
                {
                }

                /// <precondition condition="count >= 0" cref="System.ArgumentException">The count must not be negative.</precondition>
                public Records(int count) {{initializer}}
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsInaccessibleMemberInConstructor()
    {
        const string Source = """
            namespace Sample;

            public class Records
            {
                private const int Maximum = 100;

                /// <precondition {|#0:condition="count <= Maximum"|} cref="System.ArgumentException">The count is not too large.</precondition>
                public Records(int count)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition 'count <= Maximum' is not a valid condition")).ConfigureAwait(false);
    }

    [TestCase("class Records(int count)")]
    [TestCase("struct Records(int count)")]
    [TestCase("record Records(int count)")]
    [TestCase("record struct Records(int count)")]
    public async Task TestIgnoresValidConditionOnPrimaryConstructor(string declaration)
    {
        string Source = $$"""
            namespace Sample;

            /// <precondition condition="count >= 0" cref="System.ArgumentException">The count must not be negative.</precondition>
            public {{declaration}}
            {
                public int Size => count;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    // In a positional record, the parameter hides the property of the same name.
    [Test]
    public async Task TestIgnoresParameterOfPositionalRecord()
    {
        const string Source = """
            namespace Sample;

            /// <precondition condition="Count >= 0" cref="System.ArgumentException">The count must not be negative.</precondition>
            public record Records(int Count);
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [TestCase("Size >= 0")]
    [TestCase("this.Size >= 0")]
    public async Task TestReportsThisInPrimaryConstructor(string condition)
    {
        string Source = $$"""
            namespace Sample;

            /// <precondition {|#0:condition="{{condition}}"|} cref="System.ArgumentException">The count must not be negative.</precondition>
            public class Records(int count)
            {
                public int Size => count;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Precondition '{condition}' is not a valid condition")).ConfigureAwait(false);
    }

    // The documentation of a part of a partial type documents the primary constructor declared in another part.
    [Test]
    public async Task TestBindsPrimaryConstructorOfOtherPart()
    {
        const string Source = """
            namespace Sample;

            /// <precondition condition="count >= 0" cref="System.ArgumentException">The count must not be negative.</precondition>
            /// <precondition {|#0:condition="size >= 0"|} cref="System.ArgumentException">The size must not be negative.</precondition>
            public partial class Records
            {
            }

            public partial class Records(int count)
            {
                public int Size => count;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition 'size >= 0' is not a valid condition")).ConfigureAwait(false);
    }

    [TestCase("public int Count { get; set; }", "value >= 0", "set")]
    [TestCase("public int Count { get; init; }", "value >= 0", "set")]
    [TestCase("public int Count { set { } }", "value >= 0", "")]
    [TestCase("public int this[int index] { get => index; set { } }", "index >= 0", "")]
    [TestCase("public int this[int index] { get => index; set { } }", "index >= 0 && value >= index", "set")]
    [TestCase("public static int Total { get; set; }", "value >= Minimum", "set")]
    [TestCase("public int Count { get; private set; }", "value <= Limit", "set")]
    public async Task TestIgnoresValidConditionOnAccessor(string member, string condition, string accessor)
    {
        string AccessorAttribute = accessor.Length > 0 ? $" accessor=\"{accessor}\"" : string.Empty;
        string Source = $$"""
            namespace Sample;

            public class Records
            {
                public const int Minimum = 0;
                private const int Limit = 100;

                /// <precondition condition="{{condition}}" cref="System.ArgumentException"{{AccessorAttribute}}>The value is valid.</precondition>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    // A condition without accessor attribute applies to every accessor, and value does not exist in the get accessor.
    [TestCase("public int Count { get; set; }", "value >= 0", "")]
    [TestCase("public int Count { get; set; }", "value >= 0", "get")]
    [TestCase("public static int Total { get; set; }", "value >= Size", "set")]
    [TestCase("public int Count { get; private set; }", "Limit > 0", "")]
    [TestCase("public int this[int index] { get => index; set { } }", "count >= 0", "")]
    public async Task TestReportsInvalidConditionOnAccessor(string member, string condition, string accessor)
    {
        string AccessorAttribute = accessor.Length > 0 ? $" accessor=\"{accessor}\"" : string.Empty;
        string Source = $$"""
            namespace Sample;

            public class Records
            {
                private const int Limit = 100;

                public int Size { get; }

                /// <precondition {|#0:condition="{{condition}}"|} cref="System.ArgumentException"{{AccessorAttribute}}>The value is valid.</precondition>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Precondition '{condition}' is not a valid condition")).ConfigureAwait(false);
    }

    // A condition invalid for both accessors is reported once.
    [Test]
    public async Task TestReportsConditionInvalidForEveryAccessorOnce()
    {
        const string Source = """
            namespace Sample;

            public class Records
            {
                /// <precondition {|#0:condition="x is whatever"|} cref="System.ArgumentException">The value is valid.</precondition>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition 'x is whatever' is not a valid condition")).ConfigureAwait(false);
    }

    [TestCase("public interface Records", "int Count { get; set; }")]
    [TestCase("public abstract class Records", "public abstract int Count { get; set; }")]
    [TestCase("public partial class Records", "public partial int Count { get; set; }\npublic partial int Count { get => 0; set { } }")]
    public async Task TestIgnoresAccessorWithoutBody(string declaration, string member)
    {
        string Source = $$"""
            namespace Sample;

            {{declaration}}
            {
                /// <precondition condition="value >= 0" cref="System.ArgumentException" accessor="set">The count must not be negative.</precondition>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }
}
