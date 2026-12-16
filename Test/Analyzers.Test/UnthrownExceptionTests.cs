extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using UnthrownExceptionAnalyzer = Analyzers::CSharpV.Analyzers.UnthrownExceptionAnalyzer;

[TestFixture]
internal sealed class UnthrownExceptionTests
{
    private const string Id = "CSV1002";

    [Test]
    public async Task TestReportsExceptionNothingThrows()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <summary>Computes the sum of two values.</summary>
                /// <exception {|#0:cref="System.IO.FileNotFoundException"|}>The file does not exist.</exception>
                public static int Sum(int a, int b) => a + b;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Sum' documents 'FileNotFoundException', which it cannot throw")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsExceptionCaughtInMethod()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Checks a file.</summary>
                /// <exception {|#0:cref="IOException"|}>The file does not exist.</exception>
                public static bool Check(string path)
                {
                    try
                    {
                        if (!File.Exists(path))
                            throw new IOException("The file does not exist.");

                        return true;
                    }
                    catch (IOException)
                    {
                        return false;
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Check' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsExceptionOnTypeWithoutPrimaryConstructor()
    {
        const string Source = """
            namespace Sample;

            /// <summary>Reads files.</summary>
            /// <exception {|#0:cref="System.ArgumentNullException"|}>path is null.</exception>
            public class Reader
            {
                /// <summary>Initializes a new instance of the <see cref="Reader"/> class.</summary>
                public Reader()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Class 'Reader' documents 'ArgumentNullException', which it cannot throw")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresExceptionThrownByPrimaryConstructor()
    {
        const string Source = """
            using System;

            namespace Sample;

            /// <summary>Reads files.</summary>
            /// <param name="path">The path of the file.</param>
            /// <exception cref="ArgumentNullException">path is null.</exception>
            public class Reader(string path)
            {
                /// <summary>Gets the path of the file.</summary>
                public string Path { get; } = path ?? throw new ArgumentNullException(nameof(path));
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // A structure has no base constructor to call.
    [TestCase("struct")]
    [TestCase("record struct")]
    public async Task TestReportsStructPrimaryConstructorThatCannotThrow(string kind)
    {
        string Source = $$"""
            namespace Sample;

            /// <summary>A point.</summary>
            /// <param name="x">The coordinate.</param>
            /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
            public {{kind}} Point(int x)
            {
                /// <summary>Gets the coordinate.</summary>
                public readonly int X => x;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Constructor 'Point' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresThrownException()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Checks a file.</summary>
                /// <exception cref="IOException">The file does not exist.</exception>
                public static void Check(string path)
                {
                    if (!File.Exists(path))
                        throw new IOException("The file does not exist.");
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresCallToNonPrivateMember()
    {
        const string Source = """
            namespace Sample;

            public static class Files
            {
                /// <summary>Loads a file.</summary>
                /// <exception cref="System.IO.FileNotFoundException">The file does not exist.</exception>
                public static string Load(string path) => Helper.Read(path);
            }

            public static class Helper
            {
                public static string Read(string path) => path;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresDivision()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <summary>Divides two values.</summary>
                /// <exception cref="System.DivideByZeroException">The divisor is zero.</exception>
                public static int Divide(int a, int b) => a / b;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresRootException()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <summary>Computes the sum of two values.</summary>
                /// <exception cref="System.Exception">Something failed.</exception>
                public static int Sum(int a, int b) => a + b;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresNullReferenceException()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <summary>Computes the sum of two values.</summary>
                /// <exception cref="System.NullReferenceException">Something is null.</exception>
                public static int Sum(int a, int b) => a + b;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresPrivateMethodThatThrows()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Checks a file.</summary>
                /// <exception cref="IOException">The file is invalid.</exception>
                public static void Check(int length) => Validate(length);

                private static void Validate(int length)
                {
                    if (length == 0)
                        throw new IOException("The file is empty.");
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPrivateMethodThatDoesNotThrow()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <summary>Computes a value.</summary>
                /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
                public static int Compute(int value) => Twice(value) + Twice(value);

                private static int Twice(int value) => Twice2(value);

                private static int Twice2(int value) => value + value;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Compute' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresExpressionBodiedLocalFunctionThatThrows()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Checks a file.</summary>
                /// <exception cref="IOException">The file is invalid.</exception>
                public static void Check()
                {
                    Validate();

                    static void Validate() => throw new IOException("The file is empty.");
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresLocalFunctionThatThrows()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Checks a file.</summary>
                /// <exception cref="IOException">The file is invalid.</exception>
                public static void Check(int length)
                {
                    Validate();

                    void Validate()
                    {
                        if (length == 0)
                            throw new IOException("The file is empty.");
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresDelegateInvocation()
    {
        const string Source = """
            using System;

            namespace Sample;

            public static class Actions
            {
                /// <summary>Runs an action.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static void Run(Action action) => action();
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresFunctionPointerInvocation()
    {
        const string Source = """
            namespace Sample;

            public static unsafe class Actions
            {
                /// <summary>Runs an action.</summary>
                /// <param name="action">The action.</param>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static void Run(delegate*<void> action) => action();
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsCallCaughtByRootException()
    {
        const string Source = """
            using System;

            namespace Sample;

            public static class Actions
            {
                /// <summary>Runs an action.</summary>
                /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
                public static void Run(Action action)
                {
                    try
                    {
                        action();
                    }
                    catch (Exception)
                    {
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Run' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsDivisionByNonZeroConstant()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <summary>Halves a value.</summary>
                /// <exception {|#0:cref="System.DivideByZeroException"|}>The divisor is zero.</exception>
                /// <exception {|#1:cref="System.OverflowException"|}>The result overflows.</exception>
                public static int Half(int a) => a / 2;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Half' documents 'DivideByZeroException', which it cannot throw"),
            AnalyzerVerifier.Diagnostic(Id, 1, "Method 'Half' documents 'OverflowException', which it cannot throw")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresOverflowOfDivisionByMinusOne()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <summary>Divides two values.</summary>
                /// <exception cref="System.OverflowException">The result overflows.</exception>
                public static int Divide(int a, int b) => a / b;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresCheckedArithmetic()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <summary>Computes the sum of two values.</summary>
                /// <exception cref="System.OverflowException">The result overflows.</exception>
                public static int Sum(int a, int b) => checked(a + b);
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsUncheckedArithmetic()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <summary>Computes the sum of two values.</summary>
                /// <exception {|#0:cref="System.OverflowException"|}>The result overflows.</exception>
                public static int Sum(int a, int b) => a + b;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Sum' documents 'OverflowException', which it cannot throw")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresArrayElementAccess()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <summary>Gets the first value.</summary>
                /// <exception cref="System.IndexOutOfRangeException">The array is empty.</exception>
                public static int First(int[] values) => values[0];
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresExplicitCast()
    {
        const string Source = """
            namespace Sample;

            public static class Values
            {
                /// <summary>Gets a value as a string.</summary>
                /// <exception cref="System.InvalidCastException">The value is not a string.</exception>
                public static string AsString(object value) => (string)value;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // A throw; statement outside a catch clause rethrows an Exception.
    [Test]
    public async Task TestIgnoresRethrowOutsideCatchClause()
    {
        const string Source = """
            namespace Sample;

            public static class Files
            {
                /// <summary>Reads a file.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static void Read()
                {
                    {|#0:throw|};
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            DiagnosticResult.CompilerError("CS0156").WithLocation(0)).ConfigureAwait(false);
    }

    // .NET Standard 2.0 has no SwitchExpressionException, and a switch expression throws InvalidOperationException instead.
    [Test]
    public async Task TestIgnoresNonExhaustiveSwitchExpressionWithoutSwitchExpressionException()
    {
        const string Source = """
            namespace Sample;

            public static class Values
            {
                /// <summary>Gets the name of a value.</summary>
                /// <exception cref="System.InvalidOperationException">The value is unknown.</exception>
                public static string GetName(int value) => value switch
                {
                    0 => "zero",
                    1 => "one",
                };
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, ReferenceAssemblies.NetStandard.NetStandard20, isCSharpV: false).ConfigureAwait(false);
    }

    // The invocation of a delegate calls a method that is not known.
    [Test]
    public async Task TestIgnoresInvocationOfPrivateDelegate()
    {
        const string Source = """
            namespace Sample;

            public sealed class Notifier
            {
                private readonly Handler Callback = () => { };

                private delegate void Handler();

                /// <summary>Runs.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public void Run() => Callback();
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // A switch expression throws SwitchExpressionException, which is not related to the other exceptions that derive from InvalidOperationException.
    [Test]
    public async Task TestReportsUnrelatedExceptionOfSwitchExpression()
    {
        const string Source = """
            namespace Sample;

            public static class Values
            {
                /// <summary>Gets the name of a value.</summary>
                /// <exception {|#0:cref="System.ObjectDisposedException"|}>The value is unknown.</exception>
                public static string GetName(int value) => value switch
                {
                    0 => "zero",
                    1 => "one",
                };
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'GetName' documents 'ObjectDisposedException', which it cannot throw")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresNonExhaustiveSwitchExpression()
    {
        const string Source = """
            namespace Sample;

            public static class Values
            {
                /// <summary>Gets the name of a value.</summary>
                /// <exception cref="System.InvalidOperationException">The value is unknown.</exception>
                public static string GetName(int value) => value switch
                {
                    0 => "zero",
                    1 => "one",
                };
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsExhaustiveSwitchExpression()
    {
        const string Source = """
            namespace Sample;

            public static class Values
            {
                /// <summary>Gets the name of a value.</summary>
                /// <exception {|#0:cref="System.InvalidOperationException"|}>The value is unknown.</exception>
                public static string GetName(int value) => value switch
                {
                    0 => "zero",
                    _ => "other",
                };
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'GetName' documents 'InvalidOperationException', which it cannot throw")).ConfigureAwait(false);
    }

    [TestCase("System.Collections.Generic.List<int> items", "foreach (int Item in items) { }")]
    [TestCase("System.IDisposable resource", "using (resource) { }")]
    [TestCase("System.IO.Stream stream", "using System.IO.Stream Local = stream;")]
    [TestCase("object gate", "lock (gate) { }")]
    [TestCase("System.Collections.Generic.KeyValuePair<int, int> pair", "(int Key, int Value) = pair;")]
    [TestCase("System.Collections.Generic.KeyValuePair<int, int> pair", "_ = pair is (1, 2);")]
    [TestCase("System.Span<int> span", "_ = span[^1];")]
    [TestCase("System.Collections.Generic.List<int> items", "_ = items.Count;")]
    [TestCase("System.Collections.Generic.List<int> items", "items[0] = 1;")]
    [TestCase("System.Action action", "action.Invoke();")]
    [TestCase("dynamic value", "value.Run();")]
    [TestCase("int value", "_ = new System.Text.StringBuilder();")]
    [TestCase("int value", "_ = (1, null) == (1, null);")]
    [TestCase("System.AppDomain domain", "domain.ProcessExit += (sender, args) => { };")]
    [TestCase("System.Numerics.BigInteger value", "_ = value + value;")]
    [TestCase("System.Numerics.BigInteger value", "value++;")]
    [TestCase("System.Numerics.BigInteger value", "value += value;")]
    [TestCase("System.Collections.Immutable.ImmutableArray<int> values", "values = [1, 2];")]
    [TestCase("string text", "_ = text[1..];")]
    [TestCase("System.AppDomain domain", "domain.ProcessExit -= (sender, args) => { };")]
    public async Task TestIgnoresImplicitCall(string parameter, string statement)
    {
        string Source = $$"""
            namespace Sample;

            public static class Calls
            {
                /// <summary>Runs a statement.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static void Run({{parameter}})
                {
                    {{statement}}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("decimal value", "_ = (int)value;")]
    [TestCase("int value", "_ = (decimal)value * 2;")]
    [TestCase("long value", "_ = checked((int)value);")]
    [TestCase("int[] values", "checked { values[0]++; }")]
    public async Task TestIgnoresOverflow(string parameter, string statement)
    {
        string Source = $$"""
            namespace Sample;

            public static class Numbers
            {
                /// <summary>Runs a statement.</summary>
                /// <exception cref="System.OverflowException">The result overflows.</exception>
                public static void Run({{parameter}})
                {
                    {{statement}}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresAwait()
    {
        const string Source = """
            using System.Threading.Tasks;

            namespace Sample;

            public static class Calls
            {
                /// <summary>Waits for a task.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static async Task Run(Task task) => await task;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresWithExpression()
    {
        const string Source = """
            namespace Sample;

            public record Point(int X);

            public static class Calls
            {
                /// <summary>Moves a point.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static Point Run(Point point) => point with { };
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresTypeParameterCreation()
    {
        const string Source = """
            namespace Sample;

            public static class Calls
            {
                /// <summary>Creates a value.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static T Run<T>()
                    where T : new()
                    => new T();
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("public static readonly int Limit = int.Parse(\"10\");")]
    [TestCase("public static int Limit { get; } = int.Parse(\"10\");")]
    public async Task TestIgnoresTypeInitializer(string declaration)
    {
        string Source = $$"""
            namespace Sample;

            public static class Settings
            {
                {{declaration}}
            }

            public static class Calls
            {
                /// <summary>Gets the limit.</summary>
                /// <exception cref="System.TypeInitializationException">The settings are invalid.</exception>
                public static int Run() => Settings.Limit;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresAbstractMethod()
    {
        const string Source = """
            namespace Sample;

            public abstract class Reader
            {
                /// <summary>Reads a file.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public abstract void Read();
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("public record Item;", "Record", "Item")]
    [TestCase("public record struct Pair;", "Record struct", "Pair")]
    [TestCase("public struct Point { }", "Struct", "Point")]
    [TestCase("public interface IItem { }", "Interface", "IItem")]
    [TestCase("public enum Kind { First }", "Enum", "Kind")]
    [TestCase("public delegate void Handler();", "Delegate", "Handler")]
    public async Task TestReportsExceptionOnType(string declaration, string kind, string name)
    {
        string Source = $$"""
            namespace Sample;

            /// <summary>A sample type.</summary>
            /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
            {{declaration}}
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"{kind} '{name}' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresStaticConstructor()
    {
        const string Source = """
            namespace Sample;

            public class Files
            {
                /// <summary>Initializes the type.</summary>
                /// <exception cref="System.IO.IOException">The settings are invalid.</exception>
                static Files()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // The constructor of a class calls the constructor of object, which does nothing.
    [TestCase("public Reader() { }")]
    [TestCase("public Reader() : base() { }")]
    [TestCase("public Reader() : this(1) { } private Reader(int count) { }")]
    [TestCase("public Reader() => _ = new object();")]
    public async Task TestReportsClassConstructorThatCannotThrow(string constructors)
    {
        string Source = $$"""
            namespace Sample;

            public class Reader
            {
                /// <summary>Initializes a new instance of the <see cref="Reader"/> class.</summary>
                /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
                {{constructors}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Constructor 'Reader' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    // The implicit call to the base constructor is to the constructor that the compiler chooses, whatever the order of the declarations.
    [TestCase("private Base(int count = 0) => throw new System.IO.IOException(); private Base() { }")]
    [TestCase("private Base(params int[] items) => throw new System.IO.IOException(); private Base(int count = 0) { }")]
    public async Task TestReportsConstructorWithImplicitBaseConstructorThatCannotThrow(string constructors)
    {
        string Source = $$"""
            namespace Sample;

            public class Base
            {
                {{constructors}}

                public class Derived : Base
                {
                    /// <summary>Initializes a new instance of the <see cref="Derived"/> class.</summary>
                    /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
                    public Derived()
                    {
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Constructor 'Derived' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    [TestCase("private Base() => throw new System.IO.IOException();")]
    [TestCase("private Base(params int[] items) => throw new System.IO.IOException();")]
    public async Task TestIgnoresPrimaryConstructorWithImplicitBaseConstructorThatThrows(string constructor)
    {
        string Source = $$"""
            namespace Sample;

            public class Base
            {
                {{constructor}}

                /// <summary>A derived type.</summary>
                /// <param name="name">The name.</param>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public class Derived(string name) : Base
                {
                    public string Name => name;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // A primary constructor without a base call calls the base constructor that the compiler would choose without arguments.
    [TestCase("private Base(int count = 0) => throw new System.IO.IOException(); private Base() { }")]
    [TestCase("private Base(params int[] items) => throw new System.IO.IOException(); private Base(int count = 0) { }")]
    [TestCase("private Base(int count) => throw new System.IO.IOException(); private Base(params int[] items) { }")]
    [TestCase("private Base(int count = 0, params int[] items) => throw new System.IO.IOException(); private Base(int count = 0, int other = 0) { }")]
    public async Task TestReportsPrimaryConstructorWithImplicitBaseConstructorThatCannotThrow(string constructors)
    {
        string Source = $$"""
            namespace Sample;

            public class Base
            {
                {{constructors}}

                /// <summary>A derived type.</summary>
                /// <param name="name">The name.</param>
                /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
                public class Derived(string name) : Base
                {
                    public string Name => name;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Constructor 'Derived' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    // Without a base constructor that can be called without arguments, the implicit base call is an error and calls nothing.
    [Test]
    public async Task TestReportsPrimaryConstructorWithoutParameterlessBaseConstructor()
    {
        const string Source = """
            namespace Sample;

            public class Base
            {
                private Base(int count) => throw new System.IO.IOException();

                /// <summary>A derived type.</summary>
                /// <param name="name">The name.</param>
                /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
                public class {|#1:Derived|}(string name) : Base
                {
                    public string Name => name;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Constructor 'Derived' documents 'IOException', which it cannot throw"),
            DiagnosticResult.CompilerError("CS7036").WithLocation(1).WithArguments("count", "Sample.Base.Base(int)")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresImplicitBaseConstructor()
    {
        const string Source = """
            namespace Sample;

            public class Base
            {
                protected Base()
                {
                }
            }

            public class Derived : Base
            {
                /// <summary>Initializes a new instance of the <see cref="Derived"/> class.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public Derived()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // The implicit base constructor is the one without parameters, or whose parameters are all optional or params, and its body is analyzed when it is private.
    [TestCase("private Base(int count) => throw new System.IO.IOException(); private Base() { }")]
    [TestCase("private Base(int count = 0) { }")]
    [TestCase("private Base(params int[] items) { }")]
    [TestCase("private Base() { } private Base(int count = 0) => throw new System.IO.IOException();")]
    public async Task TestReportsImplicitBaseConstructorThatCannotThrow(string constructors)
    {
        string Source = $$"""
            namespace Sample;

            public class Base
            {
                {{constructors}}

                public class Derived : Base
                {
                    /// <summary>Initializes a new instance of the <see cref="Derived"/> class.</summary>
                    /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
                    public Derived()
                    {
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Constructor 'Derived' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    [TestCase("System.DivideByZeroException", "int value", "value /= value;")]
    [TestCase("System.OverflowException", "int count", "_ = new int[count];")]
    [TestCase("System.ArrayTypeMismatchException", "object[] items", "items[0] = string.Empty;")]
    [TestCase("System.OverflowException", "decimal value", "value++;")]
    [TestCase("System.InvalidOperationException", "int? value", "_ = (int)value;")]
    [TestCase("System.InvalidCastException", "object[] items", "foreach (string Item in items) { }")]
    [TestCase("System.InvalidCastException", "object[] items", "foreach (int Item in items) { }")]
    [TestCase("System.OverflowException", "int value", "_ = checked(-value);")]
    [TestCase("System.DivideByZeroException", "decimal value", "_ = value / value;")]
    [TestCase("System.OverflowException", "double value", "_ = (decimal)value;")]
    [TestCase("System.OverflowException", "int count", "_ = new int[2, count];")]
    [TestCase("System.OverflowException", "int value", "_ = value / -1;")]
    [TestCase("System.DivideByZeroException", "sbyte value", "value /= value;")]
    [TestCase("System.DivideByZeroException", "byte value", "value /= value;")]
    [TestCase("System.DivideByZeroException", "short value", "value /= value;")]
    [TestCase("System.DivideByZeroException", "ushort value", "value /= value;")]
    public async Task TestIgnoresExceptionOfOperation(string exception, string parameter, string statement)
    {
        string Source = $$"""
            namespace Sample;

            public static class Operations
            {
                /// <summary>Runs a statement.</summary>
                /// <exception cref="{{exception}}">The operation fails.</exception>
                public static void Run({{parameter}})
                {
                    {{statement}}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // The target of the conversion is a type parameter, not a named type.
    [Test]
    public async Task TestIgnoresNullableConversionToTypeParameter()
    {
        const string Source = """
            namespace Sample;

            public static class Operations
            {
                /// <summary>Gets a value.</summary>
                /// <exception cref="System.InvalidOperationException">The value is missing.</exception>
                public static T Run<T>(T? value)
                    where T : struct
                    => (T)value;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // A call to an instance method needs an instance, so the type is already initialized.
    [Test]
    public async Task TestReportsInstanceCallOnTypeWithStaticConstructor()
    {
        const string Source = """
            namespace Sample;

            public class Settings
            {
                static Settings()
                {
                }

                /// <summary>Runs.</summary>
                /// <exception {|#0:cref="System.TypeInitializationException"|}>The settings are invalid.</exception>
                public void Run() => Reset();

                private void Reset()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Run' documents 'TypeInitializationException', which it cannot throw")).ConfigureAwait(false);
    }

    // A static field or property without an initializer, a constant and a static method need no type initializer.
    [Test]
    public async Task TestReportsTypeWithoutTypeInitializer()
    {
        const string Source = """
            namespace Sample;

            public static class Settings
            {
                public const int Limit = 10;

                public static int Count;

                public static int Total { get; set; }

                public static void Reset() => Count = 0;
            }

            public static class Calls
            {
                /// <summary>Gets the count.</summary>
                /// <exception {|#0:cref="System.TypeInitializationException"|}>The settings are invalid.</exception>
                public static int Run() => Settings.Count;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Run' documents 'TypeInitializationException', which it cannot throw")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsTypeInitializerOfConstant()
    {
        const string Source = """
            namespace Sample;

            public static class Settings
            {
                public const int Limit = 10;

                static Settings()
                {
                }
            }

            public static class Calls
            {
                /// <summary>Gets the limit.</summary>
                /// <exception {|#0:cref="System.TypeInitializationException"|}>The settings are invalid.</exception>
                public static int Run() => Settings.Limit;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Run' documents 'TypeInitializationException', which it cannot throw")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresDisposeOfRefStruct()
    {
        const string Source = """
            namespace Sample;

            public ref struct Scope
            {
                public void Dispose()
                {
                }
            }

            public static class Calls
            {
                /// <summary>Runs in a scope.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static void Run()
                {
                    Scope Local = default;

                    using (Local)
                    {
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // A private extern member, whether a method, an accessor or a local function, runs code the analyzer does not see.
    [TestCase("Execute()", "[DllImport(\"native.dll\")] private static extern void Execute();")]
    [TestCase("_ = Count", "private static extern int Count { [DllImport(\"native.dll\")] get; }")]
    [TestCase("Execute(); [DllImport(\"native.dll\")] static extern void Execute()", "")]
    public async Task TestIgnoresCallOfPrivateExternMember(string statement, string member)
    {
        string Source = $$"""
            using System.Runtime.InteropServices;

            namespace Sample;

            public static class Calls
            {
                /// <summary>Runs native code.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static void Run() { {{statement}}; }

                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresPartialMethodThatThrows()
    {
        const string Source = """
            namespace Sample;

            public static partial class Calls
            {
                /// <summary>Runs.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static void Run() => Validate();

                static partial void Validate();

                static partial void Validate() => throw new System.IO.IOException("The file is invalid.");
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // The documentation of a partial method is on its definition, and the code in its implementation.
    [Test]
    public async Task TestIgnoresDocumentedPartialDefinitionWhoseImplementationThrows()
    {
        const string Source = """
            namespace Sample;

            public static partial class Calls
            {
                /// <summary>Validates.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static partial void Validate();

                public static partial void Validate() => throw new System.IO.IOException("The file is invalid.");
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsDocumentedPartialDefinitionWhoseImplementationDoesNotThrow()
    {
        const string Source = """
            namespace Sample;

            public static partial class Calls
            {
                /// <summary>Validates.</summary>
                /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
                public static partial void Validate();

                public static partial void Validate()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Validate' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPartialMethodWithoutImplementation()
    {
        const string Source = """
            namespace Sample;

            public static partial class Calls
            {
                /// <summary>Runs.</summary>
                /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
                public static void Run() => Validate();

                static partial void Validate();
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Run' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    // A call to a private partial member targets its definition, and the code is in its implementation.
    [TestCase("private partial int Count { get; }", "private partial int Count { get => throw new System.IO.IOException(); }", "_ = Count;")]
    [TestCase("private partial event System.Action Changed;", "private partial event System.Action Changed { add => throw new System.IO.IOException(); remove { } }", "Changed += Run;")]
    [TestCase("private partial Table();", "private partial Table() => throw new System.IO.IOException();", "_ = new Table();")]
    public async Task TestIgnoresPrivatePartialMemberThatThrows(string definition, string implementation, string statement)
    {
        string Source = $$"""
            namespace Sample;

            public partial class Table
            {
                {{definition}}

                {{implementation}}

                /// <summary>Runs.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public void Run()
                {
                    {{statement}}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("private partial int Count { get; }", "private partial int Count { get => 0; }", "_ = Count;")]
    [TestCase("private partial event System.Action Changed;", "private partial event System.Action Changed { add { } remove { } }", "Changed += Run;")]
    [TestCase("private partial Table();", "private partial Table() { }", "_ = new Table();")]
    public async Task TestReportsPrivatePartialMemberThatDoesNotThrow(string definition, string implementation, string statement)
    {
        string Source = $$"""
            namespace Sample;

            public partial class Table
            {
                {{definition}}

                {{implementation}}

                /// <summary>Runs.</summary>
                /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
                public void Run()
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

    // An assignment through a property that returns a reference calls its get accessor.
    [Test]
    public async Task TestIgnoresAssignmentThroughRefPropertyThatThrows()
    {
        const string Source = """
            namespace Sample;

            public static class Values
            {
                private static ref int Slot
                {
                    get { throw new System.IO.IOException(); }
                }

                /// <summary>Runs.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static void Run() => Slot = 1;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // Adding a handler calls the add accessor of the event, and removing it calls the remove accessor.
    [TestCase("throw new System.IO.IOException();", "", "Changed += Handle;")]
    [TestCase("", "throw new System.IO.IOException();", "Changed -= Handle;")]
    public async Task TestIgnoresPrivateEventAccessorThatThrows(string add, string remove, string statement)
    {
        string Source = $$"""
            namespace Sample;

            public class Notifier
            {
                private event System.Action Changed
                {
                    add { {{add}} }
                    remove { {{remove}} }
                }

                /// <summary>Runs.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public void Run()
                {
                    {{statement}}
                }

                private static void Handle()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // The Dispose method of a resource can be an explicit implementation of the interface.
    [TestCase("System.IDisposable", "void System.IDisposable.Dispose() { }", "void", "using (resource) { }")]
    [TestCase("System.IAsyncDisposable", "System.Threading.Tasks.ValueTask System.IAsyncDisposable.DisposeAsync() => default;", "async System.Threading.Tasks.Task", "await using (resource) { }")]
    public async Task TestReportsExplicitDisposeThatDoesNotThrow(string interfaceName, string dispose, string returnType, string statement)
    {
        string Source = $$"""
            namespace Sample;

            public sealed class Resource : {{interfaceName}}
            {
                {{dispose}}

                /// <summary>Runs.</summary>
                /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
                public static {{returnType}} Run(Resource resource)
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

    [Test]
    public async Task TestReportsPrivateAutoProperty()
    {
        const string Source = """
            namespace Sample;

            public static class Calls
            {
                /// <summary>Gets the count.</summary>
                /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
                public static int Run() => Count;

                private static int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Run' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresPrivatePropertyThatThrows()
    {
        const string Source = """
            namespace Sample;

            public static class Calls
            {
                /// <summary>Gets the count.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static int Run() => Count;

                private static int Count
                {
                    get
                    {
                        throw new System.IO.IOException("The file is invalid.");
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresPrivateMethodInOtherFile()
    {
        const string Source = """
            namespace Sample;

            public static partial class Files
            {
                /// <summary>Checks a file.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static void Check() => Validate();
            }
            """;

        const string OtherSource = """
            namespace Sample;

            public static partial class Files
            {
                private static void Validate() => throw new System.IO.IOException("The file is invalid.");
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, OtherSource, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsExceptionThatNoThrowMethodCannotThrow()
    {
        const string Source = """
            using CSharpV.Models;

            namespace Sample;

            public static class Names
            {
                /// <summary>Builds a name.</summary>
                /// <exception {|#0:cref="System.InvalidOperationException"|}>The name is invalid.</exception>
                public static string Build() => StringFormatHelper.ToNamespaceQualifiedName(["Sample", "Names"]);
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            [Sample.DataModelExtensions],
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Build' documents 'InvalidOperationException', which it cannot throw")).ConfigureAwait(false);
    }

    [TestCase("System.ArgumentException")]
    [TestCase("System.ArgumentNullException")]
    [TestCase("System.Exception")]
    public async Task TestIgnoresPreconditionExceptionOfNoThrowMethod(string exception)
    {
        string Source = $$"""
            using CSharpV.Models;

            namespace Sample;

            public static class Names
            {
                /// <summary>Builds a name.</summary>
                /// <exception cref="{{exception}}">The name is invalid.</exception>
                public static string Build() => StringFormatHelper.ToNamespaceQualifiedName(["Sample", "Names"]);
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, [Sample.DataModelExtensions], isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("System.ArgumentException", "ArgumentException")]
    [TestCase("System.InvalidOperationException", "InvalidOperationException")]
    public async Task TestReportsExceptionThatNoThrowMethodWithoutPreconditionCannotThrow(string exception, string exceptionName)
    {
        string Source = $$"""
            using CSharpV.Models;

            namespace Sample;

            public static class Names
            {
                /// <summary>Checks names.</summary>
                /// <returns><see langword="true"/> if the names are valid.</returns>
                /// <exception {|#0:cref="{{exception}}"|}>The names are invalid.</exception>
                public static bool Check() => IdentifierHelper.AreValidIdentifiers(["Sample", "Names"]);
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            [Sample.DataModelExtensions],
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Method 'Check' documents '{exceptionName}', which it cannot throw")).ConfigureAwait(false);
    }

    [TestCase("segment.Equals(segment)")]
    [TestCase("segment.GetHashCode()")]
    public async Task TestIgnoresMethodWithInheritedContract(string expression)
    {
        string Source = $$"""
            using CSharpV.Models;

            namespace Sample;

            public static class Segments
            {
                /// <summary>Uses a segment.</summary>
                /// <param name="segment">The segment.</param>
                /// <returns>A value computed from the segment.</returns>
                /// <exception cref="System.InvalidOperationException">The segment is invalid.</exception>
                public static object Use(ParameterTypeSegment segment) => {{expression}};
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, [Sample.DataModelExtensions], isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresMethodWhoseInheritedMethodIsMissing()
    {
        // A version of the assembly that the catalog describes, in which the method no longer overrides the method it inherits its contract from.
        const string StandInSource = """
            [assembly: System.Reflection.AssemblyVersion("3.0.1.12")]

            namespace CSharpV.Models;

            public sealed class ParameterTypeSegment
            {
                public new int GetHashCode() => 0;
            }
            """;

        const string Source = """
            using CSharpV.Models;

            namespace Sample;

            public static class Segments
            {
                /// <summary>Uses a segment.</summary>
                /// <param name="segment">The segment.</param>
                /// <returns>A value computed from the segment.</returns>
                /// <exception cref="System.InvalidOperationException">The segment is invalid.</exception>
                public static int Use(ParameterTypeSegment segment) => segment.GetHashCode();
            }
            """;

        MetadataReference StandIn = await Sample.CompileAsync("CSharpV.DataModelExtensions", StandInSource).ConfigureAwait(false);

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, [StandIn], isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("Target.Run()")]
    [TestCase("Inheriting.Run()")]
    [TestCase("implementer.Second()")]
    public async Task TestReportsExceptionThatFakeContractExcludes(string call)
    {
        string Source = $$"""
            using Fake0123456789;

            namespace Sample;

            public static class Calls
            {
                /// <summary>Makes a call.</summary>
                /// <param name="implementer">An implementer.</param>
                /// <exception {|#0:cref="System.InvalidOperationException"|}>The call failed.</exception>
                public static void Use(Implementer implementer) => {{call}};
            }
            """;

        MetadataReference Fake = await Sample.CompileFakeAsync().ConfigureAwait(false);

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            [Fake],
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Use' documents 'InvalidOperationException', which it cannot throw")).ConfigureAwait(false);
    }

    [TestCase("Cycle.First()")]
    [TestCase("Throwing.Run(1)")]
    [TestCase("implementer.Other()")]
    public async Task TestIgnoresCallThatFakeContractDoesNotExclude(string call)
    {
        string Source = $$"""
            using Fake0123456789;

            namespace Sample;

            public static class Calls
            {
                /// <summary>Makes a call.</summary>
                /// <param name="implementer">An implementer.</param>
                /// <exception cref="System.InvalidOperationException">The call failed.</exception>
                public static void Use(Implementer implementer) => {{call}};
            }
            """;

        MetadataReference Fake = await Sample.CompileFakeAsync().ConfigureAwait(false);

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, [Fake], isCSharpV: false).ConfigureAwait(false);
    }

    // An extension method called in its reduced form is found in the catalog as the static method, and the operator is called implicitly.
    [TestCase("_ = text.Measure()")]
    [TestCase("_ = Extensions.Measure(text)")]
    [TestCase("counter++")]
    public async Task TestReportsExceptionThatFakeContractOfHiddenCallExcludes(string statement)
    {
        string Source = $$"""
            using Fake0123456789;

            namespace Sample;

            public static class Calls
            {
                /// <summary>Makes a call.</summary>
                /// <param name="text">A text.</param>
                /// <param name="counter">A counter.</param>
                /// <exception {|#0:cref="System.InvalidOperationException"|}>The call failed.</exception>
                public static void Use(string text, Counter counter) { {{statement}}; }
            }
            """;

        MetadataReference Fake = await Sample.CompileFakeAsync().ConfigureAwait(false);

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            [Fake],
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Use' documents 'InvalidOperationException', which it cannot throw")).ConfigureAwait(false);
    }

    // The contract of Handler.Invoke is wrong on purpose: a delegate runs whatever method it refers to, so its invocation can throw anything.
    [Test]
    public async Task TestIgnoresFakeContractOfDelegateInvocation()
    {
        const string Source = """
            using Fake0123456789;

            namespace Sample;

            public static class Calls
            {
                /// <summary>Makes a call.</summary>
                /// <param name="handler">A handler.</param>
                /// <exception cref="System.InvalidOperationException">The call failed.</exception>
                public static void Use(Handler handler) => handler();
            }
            """;

        MetadataReference Fake = await Sample.CompileFakeAsync().ConfigureAwait(false);

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, [Fake], isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("completed.Value = 1")]
    [TestCase("_ = completing.RemoveExceptions(string.Empty)")]
    public async Task TestReportsExceptionThatCompletedContractExcludes(string access)
    {
        string Source = $$"""
            using Fake0123456789;

            namespace Sample;

            public static class Accesses
            {
                /// <summary>Accesses a member.</summary>
                /// <param name="completed">An object with contracts.</param>
                /// <param name="completing">An object with contracts that complete inherited contracts.</param>
                /// <exception {|#0:cref="System.InvalidOperationException"|}>The access failed.</exception>
                public static void Use(Completed completed, Completing completing) => {{access}};
            }
            """;

        MetadataReference Fake = await Sample.CompileFakeAsync().ConfigureAwait(false);

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            [Fake],
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Use' documents 'InvalidOperationException', which it cannot throw")).ConfigureAwait(false);
    }

    [TestCase("_ = completed.Run(string.Empty)", "System.InvalidOperationException")]
    [TestCase("_ = completed.Value", "System.InvalidOperationException")]
    [TestCase("completed.Value = 1", "System.ArgumentOutOfRangeException")]
    [TestCase("_ = completing.AddException(string.Empty)", "System.InvalidOperationException")]
    [TestCase("_ = completing.AddException(string.Empty)", "System.FormatException")]
    [TestCase("_ = completing.RemoveExceptions(string.Empty)", "System.ArgumentNullException")]
    [TestCase("_ = completing.ReplacePreconditions(string.Empty)", "System.InvalidOperationException")]
    [TestCase("_ = completing.RemovePreconditions(string.Empty)", "System.InvalidOperationException")]
    [TestCase("_ = completing.AddPostcondition(string.Empty)", "System.InvalidOperationException")]
    [TestCase("_ = completing.Value", "System.InvalidOperationException")]
    [TestCase("completing.Value = 1", "System.InvalidOperationException")]
    public async Task TestIgnoresAccessThatCompletedContractDoesNotExclude(string access, string exception)
    {
        string Source = $$"""
            using Fake0123456789;

            namespace Sample;

            public static class Accesses
            {
                /// <summary>Accesses a member.</summary>
                /// <param name="completed">An object with contracts.</param>
                /// <param name="completing">An object with contracts that complete inherited contracts.</param>
                /// <exception cref="{{exception}}">The access failed.</exception>
                public static void Use(Completed completed, Completing completing) => {{access}};
            }
            """;

        MetadataReference Fake = await Sample.CompileFakeAsync().ConfigureAwait(false);

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, [Fake], isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("_ = holder.Value")]
    [TestCase("_ = holder.ReadOnly")]
    [TestCase("_ = holder[0]")]
    [TestCase("holder[0] = 1")]
    [TestCase("(holder[0], holder[1]) = (1, 2)")]
    [TestCase("_ = inheriting.Value")]
    [TestCase("_ = implementer.Value")]
    [TestCase("implementer.Value = 1")]
    [TestCase("_ = derived.Value")]
    [TestCase("derived.Value = 1")]
    public async Task TestReportsExceptionThatFakePropertyContractExcludes(string access)
    {
        string Source = $$"""
            using Fake0123456789;

            namespace Sample;

            public static class Accesses
            {
                /// <summary>Accesses a property.</summary>
                /// <param name="holder">A holder.</param>
                /// <param name="inheriting">A holder that inherits contracts.</param>
                /// <param name="implementer">A holder that implements an interface.</param>
                /// <param name="derived">A holder that overrides a property.</param>
                /// <exception {|#0:cref="System.InvalidOperationException"|}>The access failed.</exception>
                public static void Use(Holder holder, HolderInheriting inheriting, HolderImplementer implementer, HolderDerived derived) => {{access}};
            }
            """;

        MetadataReference Fake = await Sample.CompileFakeAsync().ConfigureAwait(false);

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            [Fake],
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Use' documents 'InvalidOperationException', which it cannot throw")).ConfigureAwait(false);
    }

    [TestCase("holder.Value = 1")]
    [TestCase("holder.Value++")]
    [TestCase("holder.Value += 1")]
    [TestCase("holder.ReadOnly = 1")]
    [TestCase("_ = inheriting.Run")]
    [TestCase("_ = cycle.First")]
    [TestCase("_ = implementer.Other")]
    [TestCase("_ = implementer.Count")]
    public async Task TestIgnoresAccessThatFakePropertyContractDoesNotExclude(string access)
    {
        string Source = $$"""
            using Fake0123456789;

            namespace Sample;

            public static class Accesses
            {
                /// <summary>Accesses a property.</summary>
                /// <param name="holder">A holder.</param>
                /// <param name="inheriting">A holder that inherits contracts.</param>
                /// <param name="cycle">A holder whose contracts inherit from each other.</param>
                /// <param name="implementer">A holder that implements an interface.</param>
                /// <exception cref="System.InvalidOperationException">The access failed.</exception>
                public static void Use(Holder holder, HolderInheriting inheriting, HolderCycle cycle, HolderImplementer implementer) => {{access}};
            }
            """;

        MetadataReference Fake = await Sample.CompileFakeAsync().ConfigureAwait(false);

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, [Fake], isCSharpV: false).ConfigureAwait(false);
    }

    // A member that overrides a base member inherits its contract, even when it also implements an interface member.
    [TestCase("derived.Run()")]
    [TestCase("both.Run()")]
    [TestCase("_ = holder.Value")]
    [TestCase("holder.Value = 1")]
    public async Task TestReportsExceptionThatOverriddenFakeContractExcludes(string access)
    {
        string Source = $$"""
            using Fake0123456789;

            namespace Sample;

            public static class Accesses
            {
                /// <summary>Accesses a member.</summary>
                /// <param name="derived">An object that overrides a method.</param>
                /// <param name="both">An object that overrides a method and implements an interface.</param>
                /// <param name="holder">A holder that overrides a property and implements an interface.</param>
                /// <exception {|#0:cref="System.InvalidOperationException"|}>The access failed.</exception>
                public static void Use(MethodDerived derived, Both both, HolderBoth holder) => {{access}};
            }
            """;

        MetadataReference Fake = await Sample.CompileFakeAsync().ConfigureAwait(false);

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            [Fake],
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Use' documents 'InvalidOperationException', which it cannot throw")).ConfigureAwait(false);
    }

    // The interface members that Both and HolderBoth implement have contracts that do not exclude any exception.
    [TestCase("((IBoth)both).Run()")]
    [TestCase("_ = ((IHolderBoth)holder).Value")]
    [TestCase("((IHolderBoth)holder).Value = 1")]
    public async Task TestIgnoresAccessThroughInterfaceOfFakeContract(string access)
    {
        string Source = $$"""
            using Fake0123456789;

            namespace Sample;

            public static class Accesses
            {
                /// <summary>Accesses a member.</summary>
                /// <param name="both">An object that overrides a method and implements an interface.</param>
                /// <param name="holder">A holder that overrides a property and implements an interface.</param>
                /// <exception cref="System.InvalidOperationException">The access failed.</exception>
                public static void Use(Both both, HolderBoth holder) => {{access}};
            }
            """;

        MetadataReference Fake = await Sample.CompileFakeAsync().ConfigureAwait(false);

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, [Fake], isCSharpV: false).ConfigureAwait(false);
    }

    // Version 1.0.0.0 of the catalog has no contract for Versioned.Run, so the contract is found only if the exact version is selected.
    [Test]
    public async Task TestReportsExceptionThatFakeContractOfExactVersionExcludes()
    {
        const string Source = """
            using Fake0123456789;

            namespace Sample;

            public static class Calls
            {
                /// <summary>Makes a call.</summary>
                /// <exception {|#0:cref="System.InvalidOperationException"|}>The call failed.</exception>
                public static void Use() => Versioned.Run();
            }
            """;

        MetadataReference Fake = await Sample.CompileSecondFakeAsync().ConfigureAwait(false);

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            [Fake],
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Use' documents 'InvalidOperationException', which it cannot throw")).ConfigureAwait(false);
    }

    [TestCase("_ = Name")]
    [TestCase("text += Name")]
    public async Task TestReportsPrivatePropertyReadFromSetterThatThrows(string access)
    {
        string Source = $$"""
            namespace Sample;

            public static class Accesses
            {
                /// <summary>Accesses a property.</summary>
                /// <param name="text">A text.</param>
                /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
                public static void Use(string text) => {{access}};

                private static string Name
                {
                    get => string.Empty;
                    set => throw new System.IO.IOException("The file is invalid.");
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Use' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    [TestCase("Name = text")]
    [TestCase("Name += text")]
    [TestCase("Name ??= text")]
    [TestCase("(Name, text) = (text, text)")]
    [TestCase("(text, (Name, text)) = (text, (text, text))")]
    public async Task TestIgnoresPrivatePropertyWrittenToSetterThatThrows(string access)
    {
        string Source = $$"""
            namespace Sample;

            public static class Accesses
            {
                /// <summary>Accesses a property.</summary>
                /// <param name="text">A text.</param>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static void Use(string text) => {{access}};

                private static string? Name
                {
                    get => null;
                    set => throw new System.IO.IOException("The file is invalid.");
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsAssignmentOfPropertyReturningReference()
    {
        const string Source = """
            namespace Sample;

            public static class Accesses
            {
                private static int Field;

                /// <summary>Assigns the field.</summary>
                /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
                public static void Use() => Reference = 1;

                private static ref int Reference => ref Field;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Use' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    // A tag without an accessor attribute is reported only if no accessor can throw. It names the property, or its only accessor.
    [TestCase("", "get => Text; set => Text = value;", "Property 'Content'")]
    [TestCase("", "get; set;", "Property 'Content'")]
    [TestCase("", "get; init;", "Property 'Content'")]
    [TestCase("", "get => Text;", "Getter of property 'Content'")]
    [TestCase("", "set => Text = value;", "Setter of property 'Content'")]
    [TestCase(" accessor=\"set\"", "get => Read(); set => Text = value;", "Setter of property 'Content'")]
    [TestCase(" accessor=\"get\"", "get => Text; init => Write(value);", "Getter of property 'Content'")]
    public async Task TestReportsAccessorThatCannotThrow(string accessor, string accessors, string name)
    {
        string Source = $$"""
            using System.IO;

            namespace Sample;

            public class Document
            {
                private string Text = string.Empty;

                /// <summary>Gets or sets the content.</summary>
                /// <exception {|#0:cref="IOException"|}{{accessor}}>The file cannot be accessed.</exception>
                public string Content { {{accessors}} }

                private static string Read() => throw new IOException();

                private static void Write(string text) => throw new IOException(text);
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"{name} documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    [TestCase("", "get => Read(); set => Write(value);")]
    [TestCase("", "get => Text; set => Write(value);")]
    [TestCase("", "get => Read(); set => Text = value;")]
    [TestCase("", "get; init => field = value ?? throw new IOException();")]
    [TestCase(" accessor=\"set\"", "get => Text; set => Write(value);")]
    [TestCase(" accessor=\"set\"", "get => Text; init => Write(value);")]
    [TestCase(" accessor=\"get\"", "get => Read(); set => Text = value;")]
    [TestCase(" accessor=\"Get\"", "get => Text; set => Text = value;")]
    [TestCase(" accessor=\"set\"", "get => Text;")]
    public async Task TestIgnoresAccessorThatCanThrow(string accessor, string accessors)
    {
        string Source = $$"""
            using System.IO;

            namespace Sample;

            public class Document
            {
                private string Text = string.Empty;

                /// <summary>Gets or sets the content.</summary>
                /// <exception cref="IOException"{{accessor}}>The file cannot be accessed.</exception>
                public string Content { {{accessors}} }

                private static string Read() => throw new IOException();

                private static void Write(string text) => throw new IOException(text);
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsIndexerThatCannotThrow()
    {
        const string Source = """
            namespace Sample;

            public class Table
            {
                /// <summary>Gets a value.</summary>
                /// <param name="index">The index of the value.</param>
                /// <exception {|#0:cref="System.IO.IOException"|}>The table cannot be read.</exception>
                public int this[int index] => index;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Getter of indexer 'this[int]' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsIndexerWithTwoAccessorsThatCannotThrow()
    {
        const string Source = """
            namespace Sample;

            public class Table
            {
                private int First;

                /// <summary>Gets or sets a value.</summary>
                /// <param name="index">The index of the value.</param>
                /// <exception {|#0:cref="System.IO.IOException"|}>The table cannot be read.</exception>
                public int this[int index]
                {
                    get => First;
                    set => First = value;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Indexer 'this[int]' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    // The exceptions of an accessor without a body are thrown by implementations the analyzer does not see.
    [TestCase("public abstract class Source", "public abstract int Count { get; }")]
    [TestCase("public interface ISource", "int Count { get; set; }")]
    [TestCase("public class Source", "public static extern int Count { get; }")]
    public async Task TestIgnoresAccessorWithoutBody(string type, string member)
    {
        string Source = $$"""
            namespace Sample;

            {{type}}
            {
                /// <summary>Gets the count.</summary>
                /// <exception cref="System.IO.IOException">The source cannot be read.</exception>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // Exception documents no exception, and NullReferenceException can be thrown by almost anything.
    [TestCase("System.Exception")]
    [TestCase("System.NullReferenceException")]
    public async Task TestIgnoresPropertyTagThatIsNotChecked(string exception)
    {
        string Source = $$"""
            namespace Sample;

            public class Source
            {
                /// <summary>Gets the count.</summary>
                /// <exception cref="{{exception}}">The source cannot be read.</exception>
                public int Count { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // The private members at depth 0 to 63 are examined, the throw at the end of the chain is found.
    [Test]
    public async Task TestIgnoresThrowWithinMaxDepth()
    {
        string Source = CreateCallChain(privateMemberCount: 64, isReported: false);

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // The private member at depth 64 is treated as not throwing.
    [Test]
    public async Task TestReportsThrowBeyondMaxDepth()
    {
        string Source = CreateCallChain(privateMemberCount: 65, isReported: true);

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Read' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    // A public method calls the first of a chain of private methods, each calling the next one, and the last one throws.
    private static string CreateCallChain(int privateMemberCount, bool isReported)
    {
        string Cref = isReported ? "{|#0:cref=\"IOException\"|}" : "cref=\"IOException\"";
        string CallList = string.Join(Environment.NewLine, Enumerable.Range(0, privateMemberCount - 1).Select(p => string.Create(CultureInfo.InvariantCulture, $"    private static void Read{p}() => Read{p + 1}();")));
        int LastIndex = privateMemberCount - 1;

        return string.Create(CultureInfo.InvariantCulture, $$"""
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <exception {{Cref}}>The file cannot be read.</exception>
                public static void Read() => Read0();
            {{CallList}}
                private static void Read{{LastIndex}}() => throw new IOException();
            }
            """);
    }

    // A constant of type char is compared with zero as a number.
    [TestCase("value / 'a'")]
    [TestCase("value % 'a'")]
    public async Task TestIgnoresDynamicDivisionByCharacter(string expression)
    {
        string Source = $$"""
            namespace Sample;

            public static class Division
            {
                /// <exception cref="System.NotSupportedException">The type is not supported.</exception>
                public static object Divide(dynamic value) => {{expression}};
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // A property outside a type is invalid (CS0116), and is not analyzed.
    [Test]
    public async Task TestIgnoresPropertyOutsideType()
    {
        const string Source = """
            namespace Sample;

            /// <summary>Gets the count.</summary>
            /// <exception cref="System.IO.IOException">The file is invalid.</exception>
            public int {|#0:Count|} => 1;
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            DiagnosticResult.CompilerError("CS0116").WithLocation(0)).ConfigureAwait(false);
    }

    // A constructor outside a type is invalid, and Roslyn declares it in a type of its own, whose declaration is the namespace.
    [Test]
    public async Task TestReportsConstructorOutsideType()
    {
        const string Source = """
            namespace Sample;

            /// <summary>Initializes a new instance.</summary>
            /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
            public {|#1:Reader|}()
            {
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Constructor 'Reader' documents 'IOException', which it cannot throw"),
            DiagnosticResult.CompilerError("CS0116").WithLocation(1),
            DiagnosticResult.CompilerError("CS1520").WithLocation(1)).ConfigureAwait(false);
    }

    // In invalid code, an operand such as a method group has no type: the operation calls nothing and throws nothing.
    [TestCase("foreach (int Item in {|#1:5|}) { }", "CS1579")]
    [TestCase("_ = {|#1:Run + 1|};", "CS0019")]
    [TestCase("_ = {|#1:1 / Run|};", "CS0019")]
    public async Task TestReportsInvalidOperation(string statement, string errorId)
    {
        string Source = $$"""
            namespace Sample;

            public static class Calls
            {
                /// <summary>Runs a statement.</summary>
                /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
                public static void Run()
                {
                    {{statement}}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Run' documents 'IOException', which it cannot throw"),
            DiagnosticResult.CompilerError(errorId).WithLocation(1)).ConfigureAwait(false);
    }

    // A resource without a type, in invalid code, has no known Dispose method.
    [Test]
    public async Task TestIgnoresUsingWithoutType()
    {
        const string Source = """
            namespace Sample;

            public static class Calls
            {
                /// <summary>Runs a statement.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static void Run()
                {
                    using ({|#0:Run|})
                    {
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            DiagnosticResult.CompilerError("CS1674").WithLocation(0)).ConfigureAwait(false);
    }

    // An awaiter without an IsCompleted property is invalid, and its other members are still calls.
    [Test]
    public async Task TestIgnoresAwaitWithoutIsCompleted()
    {
        const string Source = """
            namespace Sample;

            public sealed class Awaiter : System.Runtime.CompilerServices.INotifyCompletion
            {
                public void OnCompleted(System.Action continuation)
                {
                }

                public void GetResult()
                {
                }
            }

            public sealed class Awaitable
            {
                public Awaiter GetAwaiter() => new();
            }

            public static class Calls
            {
                /// <summary>Awaits a value.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static async System.Threading.Tasks.Task Run(Awaitable value)
                {
                    {|#0:await value|};
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            DiagnosticResult.CompilerError("CS0117").WithLocation(0)).ConfigureAwait(false);
    }

    // Only an explicit conversion from a nullable value type to a value type throws InvalidOperationException.
    [Test]
    public async Task TestReportsInvalidOperationOfExplicitNumericConversion()
    {
        const string Source = """
            namespace Sample;

            public static class Conversions
            {
                /// <summary>Converts a value.</summary>
                /// <param name="value">The value.</param>
                /// <returns>The converted value.</returns>
                /// <exception {|#0:cref="System.InvalidOperationException"|}>The value has no value.</exception>
                public static int Convert(long value) => (int)value;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Convert' documents 'InvalidOperationException', which it cannot throw")).ConfigureAwait(false);
    }

    // Pointer arithmetic throws no exception, even in a checked context.
    [TestCase("pointer + 1")]
    [TestCase("1 + pointer")]
    public async Task TestReportsOverflowOfCheckedPointerArithmetic(string expression)
    {
        string Source = $$"""
            namespace Sample;

            public static unsafe class Pointers
            {
                /// <summary>Moves a pointer.</summary>
                /// <param name="pointer">The pointer.</param>
                /// <returns>The next pointer.</returns>
                /// <exception {|#0:cref="System.OverflowException"|}>The pointer overflows.</exception>
                public static int* Next(int* pointer) => checked({{expression}});
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Next' documents 'OverflowException', which it cannot throw")).ConfigureAwait(false);
    }

    // A type parameter without a class constraint is not an exception, so the compiler rejects the throw, and the analyzer takes it as throwing Exception.
    [Test]
    public async Task TestIgnoresThrowOfUnconstrainedTypeParameter()
    {
        const string Source = """
            namespace Sample;

            public static class Throwers
            {
                /// <summary>Throws a value.</summary>
                /// <typeparam name="T">The type of the value.</typeparam>
                /// <param name="value">The value.</param>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static void Throw<T>(T value) => throw {|#0:value|};
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            DiagnosticResult.CompilerError("CS0029").WithLocation(0).WithArguments("T", "System.Exception")).ConfigureAwait(false);
    }
}
