extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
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
}
