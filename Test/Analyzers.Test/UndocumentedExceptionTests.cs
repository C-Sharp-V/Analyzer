extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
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

    // An attribute with a prefix is not a cref attribute, even if its local name is cref.
    [Test]
    public async Task TestReportsThrowDocumentedWithPrefixedCref()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Reads the content of a file.</summary>
                /// <exception x:cref="IOException">The file does not exist.</exception>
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

    // As in a method, an ArgumentException in a constructor is assumed to be thrown when a precondition is not met.
    [Test]
    public async Task TestIgnoresArgumentExceptionInConstructor()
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
                        throw new ArgumentException("The path is empty.", nameof(path));
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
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

    // A clause without a declaration catches every exception.
    [TestCase("catch (IOException)")]
    [TestCase("catch")]
    public async Task TestIgnoresCaughtThrow(string catchClause)
    {
        string Source = $$"""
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
                    {{catchClause}}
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

    [Test]
    public async Task TestReportsRethrownException()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Checks a file.</summary>
                public static void Check(string path)
                {
                    try
                    {
                        if (!File.Exists(path))
                            {|#0:throw new IOException("The file does not exist.");|}
                    }
                    catch (IOException)
                    {
                        throw;
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Check' may throw 'IOException', which is not documented")).ConfigureAwait(false);
    }

    // A clause whose type does not bind, such as a namespace, catches nothing.
    [Test]
    public async Task TestReportsExceptionCaughtByInvalidType()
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
                            {|#0:throw new IOException("The file does not exist.");|}

                        return true;
                    }
                    catch ({|#1:System.IO|})
                    {
                        return false;
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Check' may throw 'IOException', which is not documented"),
            DiagnosticResult.CompilerError("CS0118").WithLocation(1)).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsExceptionCaughtWithFilter()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Checks a file.</summary>
                public static bool Check(string path, bool isSilent)
                {
                    try
                    {
                        if (!File.Exists(path))
                            {|#0:throw new IOException("The file does not exist.");|}

                        return true;
                    }
                    catch (IOException) when (isSilent)
                    {
                        return false;
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Check' may throw 'IOException', which is not documented")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsThrowInFieldInitializer()
    {
        const string Source = """
            using System;

            namespace Sample;

            public class Reader
            {
                private readonly string Path = Environment.GetEnvironmentVariable("PATH") ?? {|#0:throw new InvalidOperationException("No path.")|};

                /// <summary>Initializes a new instance of the <see cref="Reader"/> class.</summary>
                public Reader()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Constructor 'Reader' may throw 'InvalidOperationException', which is not documented")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsThrowInPrimaryConstructor()
    {
        const string Source = """
            using System;

            namespace Sample;

            /// <summary>Reads files.</summary>
            /// <param name="path">The path of the file.</param>
            public class Reader(string path)
            {
                /// <summary>Gets the path of the file.</summary>
                public string Path { get; } = path ?? {|#0:throw new InvalidOperationException()|};
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Constructor 'Reader' may throw 'InvalidOperationException', which is not documented")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresConstructorChainedToThis()
    {
        const string Source = """
            using System;

            namespace Sample;

            public class Reader
            {
                private readonly string Path = Environment.GetEnvironmentVariable("PATH") ?? throw new InvalidOperationException("No path.");

                /// <summary>Initializes a new instance of the <see cref="Reader"/> class.</summary>
                /// <exception cref="InvalidOperationException">There is no path.</exception>
                public Reader()
                {
                }

                /// <summary>Initializes a new instance of the <see cref="Reader"/> class.</summary>
                /// <param name="value">A value.</param>
                public Reader(int value)
                    : this()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresOutOfMemoryException()
    {
        const string Source = """
            using System;

            namespace Sample;

            public static class Memory
            {
                /// <summary>Allocates memory.</summary>
                public static void Allocate()
                {
                    throw new InsufficientMemoryException();
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsRethrownExceptionVariable()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Checks a file.</summary>
                public static void Check(string path)
                {
                    try
                    {
                        if (!File.Exists(path))
                            {|#0:throw new IOException("The file does not exist.");|}
                    }
                    catch (IOException exception)
                    {
                        throw exception;
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Check' may throw 'IOException', which is not documented")).ConfigureAwait(false);
    }

    [TestCase("catch (IOException exception)")]
    [TestCase("catch (IOException)")]
    public async Task TestReportsThrowOfAnotherException(string catchClause)
    {
        string Source = $$"""
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Checks a file.</summary>
                public static void Check(string path)
                {
                    try
                    {
                        if (!File.Exists(path))
                            throw new IOException("The file does not exist.");
                    }
                    {{catchClause}}
                    {
                        IOException Other = new("The file is invalid.");
                        {|#0:throw Other;|}
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Check' may throw 'IOException', which is not documented")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresUnreachableRethrow()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Checks a file.</summary>
                public static void Check(string path)
                {
                    try
                    {
                        if (!File.Exists(path))
                            throw new IOException("The file does not exist.");
                    }
                    catch (IOException)
                    {
                        return;
                        throw;
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("if (false) throw new IOException(\"The file is invalid.\");")]
    [TestCase("return; throw new IOException(\"The file is invalid.\");")]
    [TestCase("return; _ = path ?? throw new IOException(\"The path is null.\");")]
    public async Task TestIgnoresUnreachableThrow(string body)
    {
        string Source = $$"""
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Checks a file.</summary>
                public static void Check(string path)
                {
                    {{body}}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsReachableThrowAfterUnreachableThrow()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Checks a file.</summary>
                public static void Check(string path)
                {
                    if (false)
                        throw new IOException("The file is invalid.");

                    if (!File.Exists(path))
                        {|#0:throw new IOException("The file does not exist.");|}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Check' may throw 'IOException', which is not documented")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsThrowInExpressionBody()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Gets a path.</summary>
                public static string Get(string path) => path ?? {|#0:throw new IOException("The path is null.")|};
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Get' may throw 'IOException', which is not documented")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresThrowOfNull()
    {
        const string Source = """
            namespace Sample;

            public static class Files
            {
                /// <summary>Fails.</summary>
                public static void Fail()
                {
                    throw null;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("<T>(T error) where T : IOException")]
    [TestCase("<T, TError>(TError error) where T : IOException where TError : T")]
    public async Task TestReportsThrowOfTypeParameter(string signature)
    {
        string Source = $$"""
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Fails with an error.</summary>
                public static void Fail{{signature}} => {|#0:throw error|};
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Fail' may throw 'IOException', which is not documented")).ConfigureAwait(false);
    }

    // A type parameter without a class constraint cannot be thrown, and its effective class is Exception.
    [Test]
    public async Task TestIgnoresThrowOfUnconstrainedTypeParameter()
    {
        const string Source = """
            namespace Sample;

            public static class Files
            {
                /// <summary>Fails with an error.</summary>
                public static void Fail<T>(T error) => throw {|#0:error|};
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            DiagnosticResult.CompilerError("CS0029").WithLocation(0).WithArguments("T", "System.Exception")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresStaticConstructor()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public class Files
            {
                /// <summary>Initializes the type.</summary>
                static Files()
                {
                    if (!File.Exists("settings.json"))
                        throw new IOException("The settings do not exist.");
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresStaticFieldInitializer()
    {
        const string Source = """
            using System;

            namespace Sample;

            public class Reader
            {
                private static readonly string Name = Environment.GetEnvironmentVariable("NAME") ?? throw new InvalidOperationException("The name is not set.");

                /// <summary>Initializes a new instance of the <see cref="Reader"/> class.</summary>
                public Reader()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsThrowInPrimaryConstructorBaseCall()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public class Base
            {
                public Base(string path)
                {
                }
            }

            /// <summary>Reads files.</summary>
            /// <param name="path">The path of the file.</param>
            public class Reader(string path) : Base(path.Length > 0 ? path : {|#0:throw new IOException("The path is empty.")|});
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Constructor 'Reader' may throw 'IOException', which is not documented")).ConfigureAwait(false);
    }

    // The throws of a method declared not to throw are reported by CSV1005, even if the nothrow tag is malformed.
    [TestCase("<nothrow/>")]
    [TestCase("<nothrow>The method does not throw.</nothrow>")]
    public async Task TestIgnoresMethodDeclaredNotToThrow(string tag)
    {
        string Source = $$"""
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Reads the content of a file.</summary>
                /// {{tag}}
                public static string Read(string path)
                {
                    if (!File.Exists(path))
                        throw new IOException("The file does not exist.");

                    return File.ReadAllText(path);
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // The nothrow tag is not supported on constructors (CSV2000), but still turns off this diagnostic.
    [Test]
    public async Task TestIgnoresConstructorDeclaredNotToThrow()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public class Reader
            {
                /// <summary>Initializes a new instance of the <see cref="Reader"/> class.</summary>
                /// <nothrow/>
                public Reader(string path)
                {
                    if (!File.Exists(path))
                        throw new IOException("The file does not exist.");
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresPrimaryConstructorDeclaredNotToThrow()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public class Base
            {
                public Base(string path)
                {
                }
            }

            /// <summary>Reads files.</summary>
            /// <nothrow/>
            public class Reader(string path) : Base(path.Length > 0 ? path : throw new IOException("The path is empty."));
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // A method with both tags is reported by CSV2010, and checked as usual.
    [Test]
    public async Task TestReportsMethodWithNoThrowAndExceptionTags()
    {
        const string Source = """
            using System;
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <exception cref="IOException">The file does not exist.</exception>
                /// <nothrow/>
                public static void Check(string path)
                {
                    if (!File.Exists(path))
                        throw new IOException("The file does not exist.");

                    if (path.Length > 100)
                        {|#0:throw new InvalidOperationException("The path is too long.");|}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Check' may throw 'InvalidOperationException', which is not documented")).ConfigureAwait(false);
    }

    [TestCase("public int Count => {|#0:throw new System.InvalidOperationException()|};", "Getter of property 'Count'")]
    [TestCase("public int Count { get { {|#0:throw new System.InvalidOperationException();|} } }", "Getter of property 'Count'")]
    [TestCase("public int Count { set => {|#0:throw new System.InvalidOperationException()|}; }", "Setter of property 'Count'")]
    [TestCase("public int Count { get => 0; init => {|#0:throw new System.InvalidOperationException()|}; }", "Init accessor of property 'Count'")]
    [TestCase("public int this[string key] => {|#0:throw new System.InvalidOperationException()|};", "Getter of indexer 'this[string]'")]
    [TestCase("public int this[int row, int column] { set => {|#0:throw new System.InvalidOperationException()|}; }", "Setter of indexer 'this[int, int]'")]
    public async Task TestReportsUndocumentedThrowInAccessor(string member, string name)
    {
        string Source = $$"""
            namespace Sample;

            public class Checker
            {
                /// <summary>Gets a value.</summary>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"{name} may throw 'InvalidOperationException', which is not documented")).ConfigureAwait(false);
    }

    [TestCase("")]
    [TestCase(" accessor=\"get\"")]
    public async Task TestIgnoresThrowDocumentedForAccessor(string accessor)
    {
        string Source = $$"""
            namespace Sample;

            public class Checker
            {
                /// <summary>Gets the count.</summary>
                /// <exception cref="System.InvalidOperationException"{{accessor}}>The checker is closed.</exception>
                public int Count => throw new System.ObjectDisposedException("Checker");
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsThrowOfAccessorNotCoveredByTag()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public class Document
            {
                private const string Path = "document.txt";

                /// <summary>Gets or sets the content of the file.</summary>
                /// <exception cref="IOException" accessor="get">The file cannot be read.</exception>
                public string Content
                {
                    get => File.Exists(Path) ? File.ReadAllText(Path) : throw new IOException("The file does not exist.");
                    set => {|#0:throw new IOException("The file is read-only.")|};
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Setter of property 'Content' may throw 'IOException', which is not documented")).ConfigureAwait(false);
    }

    // The throws of an accessor declared not to throw are reported by CSV1005, those of the other accessor by this diagnostic.
    [Test]
    public async Task TestIgnoresAccessorDeclaredNotToThrow()
    {
        const string Source = """
            namespace Sample;

            public class Checker
            {
                /// <nothrow accessor="set"/>
                public int Count
                {
                    get => {|#0:throw new System.InvalidOperationException()|};
                    set => throw new System.NotSupportedException();
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Getter of property 'Count' may throw 'InvalidOperationException', which is not documented")).ConfigureAwait(false);
    }

    // An accessor covered by both tags is reported by CSV2010, and checked as usual.
    [Test]
    public async Task TestReportsAccessorWithNoThrowAndExceptionTags()
    {
        const string Source = """
            namespace Sample;

            public class Checker
            {
                /// <exception cref="System.InvalidOperationException">The checker is closed.</exception>
                /// <nothrow/>
                public int Count => {|#0:throw new System.NotSupportedException()|};
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Getter of property 'Count' may throw 'NotSupportedException', which is not documented")).ConfigureAwait(false);
    }

    // A tag whose accessor attribute is reported by CSV2011 covers no accessor, and a tag for Exception documents no exception.
    [TestCase("<exception cref=\"System.InvalidOperationException\" accessor=\"Get\">The checker is closed.</exception>")]
    [TestCase("<exception cref=\"System.InvalidOperationException\" accessor=\"set\">The checker is closed.</exception>")]
    [TestCase("<exception cref=\"System.Exception\">The checker is closed.</exception>")]
    public async Task TestReportsThrowNotDocumentedByTag(string tag)
    {
        string Source = $$"""
            namespace Sample;

            public class Checker
            {
                /// {{tag}}
                public int Count => {|#0:throw new System.InvalidOperationException()|};
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Getter of property 'Count' may throw 'InvalidOperationException', which is not documented")).ConfigureAwait(false);
    }

    [TestCase("/// <summary>Sets the count.</summary>", "public int Count { set => throw new System.ArgumentOutOfRangeException(nameof(value)); }")]
    [TestCase("/// <summary>Gets the count.</summary>", "public int Count { get; set; }")]
    [TestCase("", "public int Count => throw new System.InvalidOperationException();")]
    public async Task TestIgnoresAccessor(string documentation, string member)
    {
        string Source = $$"""
            namespace Sample;

            public class Checker
            {
                {{documentation}}
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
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
                    /// <summary>Does nothing.</summary>
                    public static void Check()
                    {
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, new ReferenceAssemblies("none"), isCSharpV: false).ConfigureAwait(false);
    }

    // A property outside a type is invalid (CS0116), and is not analyzed.
    [Test]
    public async Task TestIgnoresPropertyOutsideType()
    {
        const string Source = """
            namespace Sample;

            /// <summary>Gets the count.</summary>
            public int {|#0:Count|} => throw new System.IO.IOException();
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            DiagnosticResult.CompilerError("CS0116").WithLocation(0)).ConfigureAwait(false);
    }
}
