extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using UndocumentedExceptionAnalyzer = Analyzers::CSharpV.Analyzers.UndocumentedExceptionAnalyzer;

[TestFixture]
internal sealed class UndocumentedExceptionTests
{
    private const string Id = "CSV1001";

    [Test]
    public async Task TestReportsUndocumentedThrow()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Reads the content of a file.</summary>
                public static string Read(string path)
                {
                    if (!File.Exists(path))
                        {|#0:throw new IOException("The file does not exist.");|}

                    return File.ReadAllText(path);
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Read' may throw 'IOException', which is not documented")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsOnlyFirstThrowOfType()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Checks two files.</summary>
                public static void Check(string first, string second)
                {
                    if (!File.Exists(first))
                        {|#0:throw new IOException("The first file does not exist.");|}

                    if (!File.Exists(second))
                        throw new IOException("The second file does not exist.");
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Check' may throw 'IOException', which is not documented")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsArgumentExceptionInConstructor()
    {
        const string Source = """
            using System;

            namespace Sample;

            public class Reader
            {
                /// <summary>Initializes a new instance of the <see cref="Reader"/> class.</summary>
                public Reader(string path)
                {
                    if (path.Length == 0)
                        {|#0:throw new ArgumentException("The path is empty.", nameof(path));|}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Constructor 'Reader' may throw 'ArgumentException', which is not documented")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresDocumentedThrow()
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

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresThrowDocumentedByBaseType()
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
                        throw new FileNotFoundException("The file does not exist.", path);
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresCaughtThrow()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Checks a file.</summary>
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

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresMethodWithoutDocumentation()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                public static void Check(string path)
                {
                    if (!File.Exists(path))
                        throw new IOException("The file does not exist.");
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresArgumentExceptionInMethod()
    {
        const string Source = """
            using System;

            namespace Sample;

            public static class Checks
            {
                /// <summary>Checks the value.</summary>
                public static void Check(string x)
                {
                    if (x.Length == 0)
                        throw new ArgumentException("The value is empty.", nameof(x));
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresThrowInLambda()
    {
        const string Source = """
            using System;
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Creates a check.</summary>
                public static Action<string> CreateCheck()
                    => path => throw new IOException(path);
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }
}
