extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using NoThrowViolationAnalyzer = Analyzers::CSharpV.Analyzers.NoThrowViolationAnalyzer;

[TestFixture]
internal sealed class NoThrowViolationTests
{
    private const string Id = "CSV1005";

    [Test]
    public async Task TestReportsThrow()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Reads the content of a file.</summary>
                /// <nothrow/>
                public static string Read(string path)
                {
                    if (!File.Exists(path))
                        {|#0:throw new IOException("The file does not exist.");|}

                    return File.ReadAllText(path);
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Read' is declared not to throw, but may throw 'IOException'")).ConfigureAwait(false);
    }

    // Unlike CSV1001, the root type Exception and NullReferenceException are not ignored.
    [TestCase("System.Exception", "Exception")]
    [TestCase("System.NullReferenceException", "NullReferenceException")]
    [TestCase("System.InvalidOperationException", "InvalidOperationException")]
    public async Task TestReportsExceptionType(string typeName, string shortName)
    {
        string Source = $$"""
            namespace Sample;

            public static class Checks
            {
                /// <nothrow/>
                public static void Check(bool isValid)
                {
                    if (!isValid)
                        {|#0:throw new {{typeName}}();|}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Method 'Check' is declared not to throw, but may throw '{shortName}'")).ConfigureAwait(false);
    }

    // The exceptions of preconditions, and those that can be thrown in any circumstances, are ignored.
    [TestCase("System.ArgumentException")]
    [TestCase("System.ArgumentNullException")]
    [TestCase("System.ArgumentOutOfRangeException")]
    [TestCase("System.OutOfMemoryException")]
    [TestCase("System.InsufficientMemoryException")]
    [TestCase("System.StackOverflowException")]
    public async Task TestIgnoresExceptionType(string typeName)
    {
        string Source = $$"""
            namespace Sample;

            public static class Checks
            {
                /// <nothrow/>
                public static void Check(bool isValid)
                {
                    if (!isValid)
                        throw new {{typeName}}();
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsOnlyFirstThrowOfEachType()
    {
        const string Source = """
            using System;
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <nothrow/>
                public static void Check(string first, string second)
                {
                    if (!File.Exists(first))
                        {|#0:throw new IOException("The first file does not exist.");|}

                    if (first == second)
                        {|#1:throw new InvalidOperationException("The files are the same.");|}

                    if (!File.Exists(second))
                        throw new IOException("The second file does not exist.");
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Check' is declared not to throw, but may throw 'IOException'"),
            AnalyzerVerifier.Diagnostic(Id, 1, "Method 'Check' is declared not to throw, but may throw 'InvalidOperationException'")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsThrowExpression()
    {
        const string Source = """
            namespace Sample;

            public static class Texts
            {
                /// <nothrow/>
                public static string Get(string? text) => text ?? {|#0:throw new System.InvalidOperationException()|};
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Get' is declared not to throw, but may throw 'InvalidOperationException'")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsRethrownException()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <nothrow/>
                public static void Check(bool isValid)
                {
                    try
                    {
                        if (!isValid)
                            {|#0:throw new IOException();|}
                    }
                    catch (IOException)
                    {
                        throw;
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Check' is declared not to throw, but may throw 'IOException'")).ConfigureAwait(false);
    }

    // A malformed nothrow tag still declares that the method does not throw.
    [Test]
    public async Task TestReportsThrowWithMalformedNoThrow()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <nothrow>The method does not throw.</nothrow>
                public static void Check(bool isValid)
                {
                    if (!isValid)
                        {|#0:throw new System.InvalidOperationException();|}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Check' is declared not to throw, but may throw 'InvalidOperationException'")).ConfigureAwait(false);
    }

    // The code of a partial method is the code of its implementation.
    [Test]
    public async Task TestReportsThrowInPartialMethodImplementation()
    {
        const string Source = """
            namespace Sample;

            public static partial class Checks
            {
                /// <nothrow/>
                public static partial void Check(bool isValid);

                public static partial void Check(bool isValid)
                {
                    if (!isValid)
                        {|#0:throw new System.InvalidOperationException();|}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Check' is declared not to throw, but may throw 'InvalidOperationException'")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresCaughtException()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <nothrow/>
                public static bool Check(bool isValid)
                {
                    try
                    {
                        if (!isValid)
                            throw new IOException();

                        return true;
                    }
                    catch (IOException)
                    {
                        return false;
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresUnreachableThrow()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <nothrow/>
                public static int Check()
                {
                    return 0;
                    throw new System.InvalidOperationException();
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // A throw in a lambda or a local function runs only when the function is invoked.
    [Test]
    public async Task TestIgnoresThrowInNestedFunctions()
    {
        const string Source = """
            using System;

            namespace Sample;

            public static class Checks
            {
                /// <nothrow/>
                public static Action Check()
                {
                    Action Lambda = () => throw new InvalidOperationException();
                    return Lambda;

                    static void Local() => throw new InvalidOperationException();
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // Calls are not considered.
    [Test]
    public async Task TestIgnoresCall()
    {
        const string Source = """
            namespace Sample;

            public static class Files
            {
                /// <nothrow/>
                public static string Read(string path) => System.IO.File.ReadAllText(path);
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // A method with both tags is reported by CSV2010, and checked by CSV1001.
    [Test]
    public async Task TestIgnoresMethodWithExceptionTag()
    {
        const string Source = """
            using System;
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <exception cref="IOException">The file does not exist.</exception>
                /// <nothrow/>
                public static void Check(bool isValid)
                {
                    if (!isValid)
                        throw new InvalidOperationException();
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresMethodWithoutNoThrow()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <summary>Checks a value.</summary>
                public static void Check(bool isValid)
                {
                    if (!isValid)
                        throw new System.InvalidOperationException();
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresMethodWithoutBody()
    {
        const string Source = """
            namespace Sample;

            public abstract class Checker
            {
                /// <nothrow/>
                public abstract void Check(bool isValid);
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // The nothrow tag applies to methods only, and is reported by CSV2000 on a constructor.
    [Test]
    public async Task TestIgnoresConstructor()
    {
        const string Source = """
            namespace Sample;

            public class Checker
            {
                /// <nothrow/>
                public Checker(bool isValid)
                {
                    if (!isValid)
                        throw new System.InvalidOperationException();
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // Without a core library that defines Exception, nothing can be thrown and the analyzer does nothing.
    [Test]
    public async Task TestIgnoresCompilationWithoutException()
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
            }

            namespace Sample
            {
                public static class Checks
                {
                    /// <nothrow/>
                    public static void Check()
                    {
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(Source, new ReferenceAssemblies("none"), isCSharpV: false).ConfigureAwait(false);
    }
}
