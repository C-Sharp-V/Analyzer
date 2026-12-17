extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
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
    [TestCase("object item", "_ = $\"{item}\";")]
    [TestCase("object item, string text", "_ = text + item;")]
    [TestCase("object item", "item += \"a\";")]
    [TestCase("int count", "_ = $\"{count:X}\";")]
    [TestCase("dynamic value", "_ = value + 1;")]
    [TestCase("dynamic value", "_ = 1 + value;")]
    [TestCase("dynamic value", "_ = -value;")]
    [TestCase("dynamic value", "value++;")]
    [TestCase("dynamic value", "value += 1;")]
    [TestCase("dynamic value, int count", "count += value;")]
    [TestCase("dynamic value", "int Count = value;")]
    [TestCase("dynamic value", "int Count = (int)value;")]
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

    [TestCase("Id id", "_ = $\"{id}\";")]
    [TestCase("Id id", "_ = \"a\" + id;")]
    [TestCase("Id id", "_ = id + \"a\";")]
    [TestCase("Id id, string text", "text += id;")]
    [TestCase("Id? id", "_ = $\"{id}\";")]
    [TestCase("Id? id, long other", "_ = id ?? other;")]
    [TestCase("Id id, int other", "id += other;")]
    [TestCase("Id id", "id++;")]
    [TestCase("Id id", "--id;")]
    [TestCase("(Id, int) pair", "(int First, int Second) = pair;")]
    [TestCase("(int, (int, Id)) pair", "int First; int Second; int Third; (First, (Second, Third)) = pair;")]
    [TestCase("(Id, int) pair", "(int, int) Copy = pair;")]
    [TestCase("(int, (int, Id)) pair", "(int, (int, int)) Copy = pair;")]
    [TestCase("(Id, int)? pair", "(int, int)? Copy = pair;")]
    [TestCase("Pinned pinned", "fixed (int* Pointer = pinned) { }")]
    [TestCase("int[] items, Pinned pinned", "fixed (int* First = items, Second = pinned) { }")]
    public async Task TestIgnoresHiddenCallToMemberThatThrows(string parameters, string statement)
    {
        string Source = $$"""
            namespace Sample;

            public readonly struct Id
            {
                public static implicit operator int(Id id) => throw new System.IO.IOException();

                public static implicit operator Id(int value) => throw new System.IO.IOException();

                public override string ToString() => throw new System.IO.IOException();
            }

            public readonly struct Pinned
            {
                public ref int GetPinnableReference() => throw new System.IO.IOException();
            }

            public static class Calls
            {
                /// <summary>Runs a statement.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static unsafe void Run({{parameters}})
                {
                    {{statement}}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresAwaitOfDynamicValue()
    {
        const string Source = """
            namespace Sample;

            public static class Calls
            {
                /// <summary>Waits for a value.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static async System.Threading.Tasks.Task Run(dynamic value) => await value;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // Locking on a System.Threading.Lock calls its EnterScope method and disposes the scope, which the catalog does not describe.
    [Test]
    public async Task TestIgnoresLockOnLockType()
    {
        const string Source = """
            namespace Sample;

            public static class Calls
            {
                /// <summary>Runs in a lock.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static void Run(System.Threading.Lock gate)
                {
                    lock (gate) { }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, ReferenceAssemblies.Net.Net90, isCSharpV: false).ConfigureAwait(false);
    }

    // Locking on a value whose type is not a named type uses Monitor.
    [Test]
    public async Task TestIgnoresLockOnTypeParameter()
    {
        const string Source = """
            namespace Sample;

            public static class Calls
            {
                /// <summary>Runs in a lock.</summary>
                /// <exception cref="System.IO.IOException">The file is invalid.</exception>
                public static void Run<T>(T gate)
                    where T : class
                {
                    lock (gate) { }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // A Lock type without an EnterScope method is a call with no known target.
    [Test]
    public async Task TestIgnoresLockOnLockTypeWithoutEnterScope()
    {
        const string Source = """
            namespace System
            {
                public class Object
                {
                }

                public abstract class ValueType
                {
                }

                public struct Void
                {
                }

                public class Exception
                {
                }
            }

            namespace System.Threading
            {
                public sealed class Lock
                {
                }
            }

            namespace Sample
            {
                public class InvalidFileException : System.Exception
                {
                }

                public static class Calls
                {
                    /// <summary>Runs in a lock.</summary>
                    /// <exception cref="InvalidFileException">The file is invalid.</exception>
                    public static void Run(System.Threading.Lock gate)
                    {
                        lock ({|#0:gate|}) { }
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            new ReferenceAssemblies("none"),
            isCSharpV: false,
            DiagnosticResult.CompilerError("CS0656").WithLocation(0).WithArguments("System.Threading.Lock", "EnterScope")).ConfigureAwait(false);
    }

    // Without Monitor, a lock is a call with no known target.
    [Test]
    public async Task TestIgnoresLockWithoutMonitor()
    {
        const string Source = """
            namespace System
            {
                public class Object
                {
                }

                public abstract class ValueType
                {
                }

                public struct Void
                {
                }

                public class Exception
                {
                }
            }

            namespace Sample
            {
                public class InvalidFileException : System.Exception
                {
                }

                public static class Calls
                {
                    /// <summary>Runs in a lock.</summary>
                    /// <exception cref="InvalidFileException">The file is invalid.</exception>
                    public static void Run(object gate)
                    {
                        lock (gate) { }
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, new ReferenceAssemblies("none"), isCSharpV: false).ConfigureAwait(false);
    }

    // Awaiting a value calls the GetAwaiter method, the IsCompleted property and the GetResult method of its awaiter, private here because the class awaits itself.
    [TestCase("", "true", "", true)]
    [TestCase("throw new System.IO.IOException();", "true", "", false)]
    [TestCase("", "throw new System.IO.IOException()", "", false)]
    [TestCase("", "true", "throw new System.IO.IOException();", false)]
    public async Task TestAwaitOfPrivateAwaiter(string getAwaiter, string isCompleted, string getResult, bool isReported)
    {
        string Source = $$"""
            namespace Sample;

            public sealed class Calls : System.Runtime.CompilerServices.INotifyCompletion
            {
                private bool IsCompleted => {{isCompleted}};

                /// <summary>Awaits the instance.</summary>
                /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
                /// <returns>The task.</returns>
                public async System.Threading.Tasks.Task Run()
                {
                    await this;
                }

                /// <inheritdoc/>
                public void OnCompleted(System.Action continuation)
                {
                }

                private Calls GetAwaiter()
                {
                    {{getAwaiter}}
                    return this;
                }

                private void GetResult()
                {
                    {{getResult}}
                }
            }
            """;

        DiagnosticResult[] ExpectedList = isReported ? [AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Run' documents 'IOException', which it cannot throw")] : [];

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, isCSharpV: false, ExpectedList).ConfigureAwait(false);
    }

    // Without IDisposable and IAsyncDisposable, a ref struct is disposed by its Dispose method.
    [TestCase("", true)]
    [TestCase("throw new InvalidFileException();", false)]
    public async Task TestUsingWithoutDisposableInterface(string dispose, bool isReported)
    {
        string Source = $$"""
            namespace System
            {
                public class Object
                {
                }

                public abstract class ValueType
                {
                }

                public struct Void
                {
                }

                public class Exception
                {
                }
            }

            namespace Sample
            {
                public class InvalidFileException : System.Exception
                {
                }

                public ref struct Resource
                {
                    private void Dispose() { {{dispose}} }

                    private static Resource Create() => default;

                    /// <summary>Uses a resource.</summary>
                    /// <exception {|#0:cref="InvalidFileException"|}>The file is invalid.</exception>
                    public static void Run()
                    {
                        using (Create()) { }
                    }
                }
            }
            """;

        DiagnosticResult[] ExpectedList = isReported ? [AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Run' documents 'InvalidFileException', which it cannot throw")] : [];

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, new ReferenceAssemblies("none"), isCSharpV: false, ExpectedList).ConfigureAwait(false);
    }
    // The accessors of a field-like event are declared by its variable and have no body.
    [TestCase("Changed += Handle;")]
    [TestCase("Changed -= Handle;")]
    public async Task TestReportsPrivateFieldLikeEventAccessor(string statement)
    {
        string Source = $$"""
            namespace Sample;

            public class Notifier
            {
                private event System.Action? Changed;

                /// <summary>Subscribes to the event.</summary>
                /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
                public void Run()
                {
                    {{statement}}
                }

                private static void Handle()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Run' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }
    [TestCase("int[] items", "int[] Copy = [.. items];")]
    [TestCase("(int, (string, bool)) pair", "_ = pair == pair;")]
    [TestCase("(int?, System.DayOfWeek) pair", "_ = pair != pair;")]
    [TestCase("(decimal, float, double, object) pair", "_ = pair == pair;")]
    [TestCase("(int, int)? pair", "_ = pair == pair;")]
    [TestCase("int count, string text, System.DayOfWeek? day, bool isSet", "_ = $\"{count}, {text}, {day}, {isSet}, {1.5m}\";")]
    [TestCase("int count, string text", "_ = text + count + 1.5 + null;")]
    [TestCase("int count, string text", "text += count;")]
    [TestCase("int? count, int other", "_ = count ?? other;")]
    [TestCase("int count, long total", "total += count;")]
    [TestCase("int? count", "count++;")]
    [TestCase("int* pointer", "pointer++;")]
    [TestCase("System.DayOfWeek day", "day++;")]
    [TestCase("(int, int) pair", "(long First, long Second) = pair;")]
    [TestCase("(int, string) pair", "(long, object) Copy = pair;")]
    [TestCase("System.Action action", "action += action;")]
    [TestCase("dynamic value", "object Copy = value;")]
    [TestCase("int value", "dynamic Copy = value;")]
    [TestCase("string text, int[] items", "fixed (char* First = text) { } fixed (int* First = items, Second = &items[0]) { }")]
    [TestCase("string text", "_ = (text, 1) == (null, 1);")]
    [TestCase("int* pointer, int count", "_ = checked(pointer + count);")]
    [TestCase("byte value", "value++;")]
    public async Task TestReportsOperationThatCallsNothing(string parameters, string statement)
    {
        string Source = $$"""
            namespace Sample;

            public static class Calls
            {
                /// <summary>Runs a statement.</summary>
                /// <exception {|#0:cref="System.IO.IOException"|}>The file is invalid.</exception>
                public static unsafe void Run({{parameters}})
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

    [TestCase("ArgumentOutOfRangeException", "int count", "_ = ^count;")]
    [TestCase("ArgumentOutOfRangeException", "int count", "_ = ^(-1);")]
    [TestCase("InvalidCastException", "(object, int) pair", "_ = ((string, int))pair;")]
    [TestCase("OverflowException", "(long, int) pair", "_ = checked(((int, int))pair);")]
    [TestCase("InvalidOperationException", "(int?, int) pair", "_ = ((int, int))pair;")]
    [TestCase("IndexOutOfRangeException", "int index", "_ = buffer[index];")]
    [TestCase("IndexOutOfRangeException", "int index", "buffer[index] = 1;")]
    [TestCase("IndexOutOfRangeException", "System.Index index", "_ = buffer[index];")]
    [TestCase("ArgumentOutOfRangeException", "System.Range range", "_ = buffer[range];")]
    public async Task TestIgnoresExceptionOfOperation(string exception, string parameter, string statement)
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
    [TestCase("ArgumentOutOfRangeException", "int index", "_ = ^1;")]
    [TestCase("InvalidCastException", "(string, int) pair", "(object, int) Copy = pair;")]
    [TestCase("DivideByZeroException", "double value", "_ = value / value;")]
    [TestCase("OverflowException", "int index", "_ = new int[2];")]
    [TestCase("InvalidCastException", "string text", "_ = (object)text;")]
    [TestCase("ArgumentOutOfRangeException", "int index", "_ = ^0;")]
    [TestCase("OverflowException", "int value", "_ = -value;")]
    [TestCase("OverflowException", "int value", "_ = value / 1;")]
    [TestCase("OverflowException", "long value", "_ = (int)value;")]
    [TestCase("InvalidOperationException", "long value", "_ = (int)value;")]
    [TestCase("InvalidOperationException", "int? value", "_ = (object)value;")]
    [TestCase("OverflowException", "int value", "value++;")]
    [TestCase("OverflowException", "int value", "decimal Result = value;")]
    public async Task TestReportsOperationThatDoesNotThrow(string exception, string parameter, string statement)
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
