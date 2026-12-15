extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using CSharpV.CodeFixes;
using NUnit.Framework;
using ObsoleteExceptionTagAnalyzer = Analyzers::CSharpV.Analyzers.ObsoleteExceptionTagAnalyzer;

[TestFixture]
internal sealed class ObsoleteExceptionTagTests
{
    private const string Id = "CSV1000";

    [Test]
    public async Task TestReportsArgumentExceptionOnMethod()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <summary>Checks the value.</summary>
                /// <exception {|#0:cref="System.ArgumentNullException"|}>x must not be null.</exception>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ObsoleteExceptionTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'exception' for 'ArgumentNullException' is obsolete, use 'precondition' instead")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresStandardCompiler()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <summary>Checks the value.</summary>
                /// <exception cref="System.ArgumentNullException">x must not be null.</exception>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ObsoleteExceptionTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("public Reader(string path) { }")]
    [TestCase("public string Path { get; set; } = string.Empty;")]
    [TestCase("public string this[string path] => path;")]
    public async Task TestReportsArgumentExceptionOnMember(string member)
    {
        string Source = $$"""
            namespace Sample;

            public class Reader
            {
                /// <summary>Initializes the reader.</summary>
                /// <exception {|#0:cref="System.ArgumentNullException"|}>path must not be null.</exception>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ObsoleteExceptionTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'exception' for 'ArgumentNullException' is obsolete, use 'precondition' instead")).ConfigureAwait(false);
    }

    // The documentation comment of a type with a primary constructor documents that constructor.
    [TestCase("class Reader(string path)")]
    [TestCase("struct Reader(string path)")]
    [TestCase("record Reader(string Path)")]
    [TestCase("record struct Reader(string Path)")]
    public async Task TestReportsArgumentExceptionOnPrimaryConstructor(string declaration)
    {
        string Source = $$"""
            namespace Sample;

            /// <summary>Reads files.</summary>
            /// <exception {|#0:cref="System.ArgumentNullException"|}>path must not be null.</exception>
            public {{declaration}};
            """;

        await AnalyzerVerifier.VerifyAsync<ObsoleteExceptionTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'exception' for 'ArgumentNullException' is obsolete, use 'precondition' instead")).ConfigureAwait(false);
    }

    // A precondition cannot replace the tag on a member that does not support contract tags.
    [TestCase("static Reader() { }")]
    [TestCase("public static Reader operator +(Reader a, Reader b) => a;")]
    [TestCase("public class Inner { }")]
    [TestCase("public event System.Action? Changed;")]
    public async Task TestIgnoresUnsupportedMember(string member)
    {
        string Source = $$"""
            namespace Sample;

            public class Reader
            {
                /// <summary>Initializes the reader.</summary>
                /// <exception cref="System.ArgumentNullException">path must not be null.</exception>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ObsoleteExceptionTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresOtherExceptionOnPrimaryConstructor()
    {
        const string Source = """
            namespace Sample;

            /// <summary>Reads files.</summary>
            /// <exception cref="System.IO.IOException">The file cannot be read.</exception>
            public class Reader(string path)
            {
                /// <summary>Gets the path.</summary>
                public string Path => path;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ObsoleteExceptionTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresOtherException()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <summary>Checks the state.</summary>
                /// <exception cref="System.InvalidOperationException">The state is invalid.</exception>
                public static void Check()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ObsoleteExceptionTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestCodeFixConvertsEmptyElementToPrecondition()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <summary>Checks the value.</summary>
                /// <exception {|#0:cref="System.ArgumentNullException"|}/>
                public static void Check(string x)
                {
                }
            }
            """;

        const string FixedSource = """
            namespace Sample;

            public static class Checks
            {
                /// <summary>Checks the value.</summary>
                /// <precondition condition="" cref="System.ArgumentNullException"/>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyCodeFixAsync<ObsoleteExceptionTagAnalyzer, ObsoleteExceptionTagCodeFixProvider>(
            Source,
            FixedSource,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'exception' for 'ArgumentNullException' is obsolete, use 'precondition' instead")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestCodeFixConvertsToPrecondition()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <summary>Checks the value.</summary>
                /// <exception {|#0:cref="System.ArgumentNullException"|}>x must not be null.</exception>
                public static void Check(string x)
                {
                }
            }
            """;

        const string FixedSource = """
            namespace Sample;

            public static class Checks
            {
                /// <summary>Checks the value.</summary>
                /// <precondition condition="" cref="System.ArgumentNullException">x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyCodeFixAsync<ObsoleteExceptionTagAnalyzer, ObsoleteExceptionTagCodeFixProvider>(
            Source,
            FixedSource,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'exception' for 'ArgumentNullException' is obsolete, use 'precondition' instead")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsDerivedTypeResolvedWithUsing()
    {
        const string Source = """
            using System;

            namespace Sample;

            public static class Records
            {
                /// <summary>Reads records.</summary>
                /// <exception {|#0:cref="ArgumentOutOfRangeException"|}>The count is negative.</exception>
                public static void ReadRecords(int count)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ObsoleteExceptionTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'exception' for 'ArgumentOutOfRangeException' is obsolete, use 'precondition' instead")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestCodeFixConvertsEmptyElement()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <summary>Checks the value.</summary>
                /// <exception {|#0:cref="System.ArgumentNullException"|}/>
                public static void Check(string x)
                {
                }
            }
            """;

        const string FixedSource = """
            namespace Sample;

            public static class Checks
            {
                /// <summary>Checks the value.</summary>
                /// <precondition condition="" cref="System.ArgumentNullException"/>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyCodeFixAsync<ObsoleteExceptionTagAnalyzer, ObsoleteExceptionTagCodeFixProvider>(
            Source,
            FixedSource,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'exception' for 'ArgumentNullException' is obsolete, use 'precondition' instead")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestCodeFixConvertsGenericType()
    {
        const string Source = """
            using System;

            namespace Sample;

            public class InvalidValueException<T> : ArgumentException
            {
            }

            public static class Checks
            {
                /// <summary>Checks the value.</summary>
                /// <exception {|#0:cref="InvalidValueException{T}"|}>x is invalid.</exception>
                public static void Check<T>(T x)
                {
                }
            }
            """;

        const string FixedSource = """
            using System;

            namespace Sample;

            public class InvalidValueException<T> : ArgumentException
            {
            }

            public static class Checks
            {
                /// <summary>Checks the value.</summary>
                /// <precondition condition="" cref="InvalidValueException{T}">x is invalid.</precondition>
                public static void Check<T>(T x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyCodeFixAsync<ObsoleteExceptionTagAnalyzer, ObsoleteExceptionTagCodeFixProvider>(
            Source,
            FixedSource,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'exception' for 'InvalidValueException' is obsolete, use 'precondition' instead")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestCodeFixConvertsAllTags()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <summary>Checks the values.</summary>
                /// <exception {|#0:cref="System.ArgumentNullException"|}>
                /// x must not be null.
                /// </exception>
                /// <exception {|#1:cref="System.ArgumentException"|}>y must not be empty.</exception>
                /// <exception cref="System.InvalidOperationException">The state is invalid.</exception>
                public static void Check(string x, string y)
                {
                }
            }
            """;

        const string FixedSource = """
            namespace Sample;

            public static class Checks
            {
                /// <summary>Checks the values.</summary>
                /// <precondition condition="" cref="System.ArgumentNullException">
                /// x must not be null.
                /// </precondition>
                /// <precondition condition="" cref="System.ArgumentException">y must not be empty.</precondition>
                /// <exception cref="System.InvalidOperationException">The state is invalid.</exception>
                public static void Check(string x, string y)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyCodeFixAsync<ObsoleteExceptionTagAnalyzer, ObsoleteExceptionTagCodeFixProvider>(
            Source,
            FixedSource,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'exception' for 'ArgumentNullException' is obsolete, use 'precondition' instead"),
            AnalyzerVerifier.Diagnostic(Id, 1, "Tag 'exception' for 'ArgumentException' is obsolete, use 'precondition' instead")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestCodeFixKeepsAccessorAttribute()
    {
        const string Source = """
            namespace Sample;

            public class Records
            {
                /// <summary>Gets or sets the count.</summary>
                /// <exception {|#0:cref="System.ArgumentOutOfRangeException"|} accessor="set">The count must not be negative.</exception>
                public int Count { get; set; }
            }
            """;

        const string FixedSource = """
            namespace Sample;

            public class Records
            {
                /// <summary>Gets or sets the count.</summary>
                /// <precondition condition="" cref="System.ArgumentOutOfRangeException" accessor="set">The count must not be negative.</precondition>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyCodeFixAsync<ObsoleteExceptionTagAnalyzer, ObsoleteExceptionTagCodeFixProvider>(
            Source,
            FixedSource,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'exception' for 'ArgumentOutOfRangeException' is obsolete, use 'precondition' instead")).ConfigureAwait(false);
    }

    // The text of the cref attribute is kept as it is written, and so is a condition that the developer already wrote. An attribute with a prefix is not the condition.
    [TestCase("{|#0:cref=\"System.ArgumentNullException, System.ArgumentException\"|}", "condition=\"\" cref=\"System.ArgumentNullException, System.ArgumentException\"")]
    [TestCase("{|#0:cref=\"System.ArgumentNullException or other\"|}", "condition=\"\" cref=\"System.ArgumentNullException or other\"")]
    [TestCase("{|#0:cref='System.ArgumentNullException'|}", "condition=\"\" cref='System.ArgumentNullException'")]
    [TestCase("condition=\"x is not null\" {|#0:cref=\"System.ArgumentNullException\"|}", "condition=\"x is not null\" cref=\"System.ArgumentNullException\"")]
    [TestCase("{|#0:cref=\"System.ArgumentNullException\"|} condition=\"x is not null\"", "cref=\"System.ArgumentNullException\" condition=\"x is not null\"")]
    [TestCase("{|#0:cref=\"System.ArgumentNullException\"|} x:condition=\"x is not null\"", "condition=\"\" cref=\"System.ArgumentNullException\" x:condition=\"x is not null\"")]
    public async Task TestFixKeepsAttributes(string attributes, string fixedAttributes)
    {
        string Source = CreateTagSource($"<exception {attributes}>x must not be null.</exception>");
        string FixedSource = CreateTagSource($"<precondition {fixedAttributes}>x must not be null.</precondition>");

        await AnalyzerVerifier.VerifyCodeFixAsync<ObsoleteExceptionTagAnalyzer, ObsoleteExceptionTagCodeFixProvider>(
            Source,
            FixedSource,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'exception' for 'ArgumentNullException' is obsolete, use 'precondition' instead")).ConfigureAwait(false);
    }

    // Without an end tag, the element extends to the end of the comment, and changing it would write in the code that follows.
    [Test]
    public async Task TestOffersNoFixWithoutEndTag()
    {
        string Source = CreateTagSource("<exception {|#0:cref=\"System.ArgumentNullException\"|}>x must not be null.");

        await AnalyzerVerifier.VerifyNoCodeFixAsync<ObsoleteExceptionTagAnalyzer, ObsoleteExceptionTagCodeFixProvider>(
            Source,
            AnalyzerVerifier.CSharpVConfigPath,
            AnalyzerVerifier.CSharpVConfig,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'exception' for 'ArgumentNullException' is obsolete, use 'precondition' instead")).ConfigureAwait(false);
    }

    private static string CreateTagSource(string tag) => $$"""
        namespace Sample;

        public static class Checks
        {
            /// {{tag}}
            public static void Check(string x)
            {
            }
        }
        """;
}
