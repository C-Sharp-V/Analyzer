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

    // The conditions are escaped to be written between the double quotes of the attribute.
    [TestCase("<paramref name=\"x\"/> is <see langword=\"null\"/>.", "string x", "x is not null")]
    [TestCase("<paramref name=\"x\"/> or <paramref name=\"y\"/> is <see langword=\"null\"/>.", "string x, string y", "x is not null &amp;&amp; y is not null")]
    [TestCase("The sum of <paramref name=\"offset\"/> and <paramref name=\"count\"/> is larger than the <paramref name=\"buffer\"/> length.", "byte[] buffer, int offset, int count", "offset + count &lt;= buffer.Length")]
    [TestCase("<paramref name=\"count\"/> is negative.", "int count", "count >= 0")]
    [TestCase("<paramref name=\"class\"/> is <see langword=\"null\"/>.", "string @class", "@class is not null")]
    [TestCase("<paramref name=\"s\"/> is <see langword=\"null\"/>.", "this string s", "s is not null")]
    [TestCase("<paramref name=\"x\"/> is not valid.", "string x", "")]
    [TestCase("x must not be null.", "string x", "")]
    public async Task TestCodeFixGeneratesCondition(string description, string parameters, string condition)
    {
        string Source = CreateMethodSource($"<exception {{|#0:cref=\"System.ArgumentNullException\"|}}>{description}</exception>", parameters);
        string FixedSource = CreateMethodSource($"<precondition condition=\"{condition}\" cref=\"System.ArgumentNullException\">{description}</precondition>", parameters);

        await AnalyzerVerifier.VerifyCodeFixAsync<ObsoleteExceptionTagAnalyzer, ObsoleteExceptionTagCodeFixProvider>(
            Source,
            FixedSource,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'exception' for 'ArgumentNullException' is obsolete, use 'precondition' instead")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestCodeFixGeneratesConditionFromSeveralLines()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <summary>Checks the value.</summary>
                /// <exception {|#0:cref="System.ArgumentNullException"|}>
                /// <paramref name="x"/> is
                /// <see langword="null"/>.
                /// </exception>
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
                /// <precondition condition="x is not null" cref="System.ArgumentNullException">
                /// <paramref name="x"/> is
                /// <see langword="null"/>.
                /// </precondition>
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

    // Each tag is matched with its own description, including when another tag has no description.
    [Test]
    public async Task TestCodeFixGeneratesConditionOfEachTag()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <summary>Checks the values.</summary>
                /// <exception {|#0:cref="System.ArgumentNullException"|}/>
                /// <exception {|#1:cref="System.ArgumentNullException"|}><paramref name="x"/> is <see langword="null"/>.</exception>
                /// <exception {|#2:cref="System.ArgumentOutOfRangeException"|}><paramref name="count"/> is negative.</exception>
                public static void Check(string x, int count)
                {
                }
            }
            """;

        const string FixedSource = """
            namespace Sample;

            public static class Checks
            {
                /// <summary>Checks the values.</summary>
                /// <precondition condition="" cref="System.ArgumentNullException"/>
                /// <precondition condition="x is not null" cref="System.ArgumentNullException"><paramref name="x"/> is <see langword="null"/>.</precondition>
                /// <precondition condition="count >= 0" cref="System.ArgumentOutOfRangeException"><paramref name="count"/> is negative.</precondition>
                public static void Check(string x, int count)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyCodeFixAsync<ObsoleteExceptionTagAnalyzer, ObsoleteExceptionTagCodeFixProvider>(
            Source,
            FixedSource,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'exception' for 'ArgumentNullException' is obsolete, use 'precondition' instead"),
            AnalyzerVerifier.Diagnostic(Id, 1, "Tag 'exception' for 'ArgumentNullException' is obsolete, use 'precondition' instead"),
            AnalyzerVerifier.Diagnostic(Id, 2, "Tag 'exception' for 'ArgumentOutOfRangeException' is obsolete, use 'precondition' instead")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestCodeFixKeepsConditionOfMatchedDescription()
    {
        string Source = CreateTagSource("<exception condition=\"x.Length > 0\" {|#0:cref=\"System.ArgumentNullException\"|}><paramref name=\"x\"/> is <see langword=\"null\"/>.</exception>");
        string FixedSource = CreateTagSource("<precondition condition=\"x.Length > 0\" cref=\"System.ArgumentNullException\"><paramref name=\"x\"/> is <see langword=\"null\"/>.</precondition>");

        await AnalyzerVerifier.VerifyCodeFixAsync<ObsoleteExceptionTagAnalyzer, ObsoleteExceptionTagCodeFixProvider>(
            Source,
            FixedSource,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'exception' for 'ArgumentNullException' is obsolete, use 'precondition' instead")).ConfigureAwait(false);
    }

    // The value parameter is a parameter only when the tag covers the setter alone, and no accessor is covered when the attribute selects a missing one.
    [TestCase("public int Count { get; set; }", " accessor=\"set\"", "<paramref name=\"value\"/> is negative.", "value >= 0")]
    [TestCase("public int Count { get; init; }", " accessor=\"set\"", "<paramref name=\"value\"/> is negative.", "value >= 0")]
    [TestCase("public int Count { get; set; }", "", "<paramref name=\"value\"/> is negative.", "")]
    [TestCase("public int Count { set { } }", " accessor=\"get\"", "<paramref name=\"value\"/> is negative.", "")]
    [TestCase("public int this[int index] { get => index; set { } }", "", "<paramref name=\"index\"/> is negative.", "index >= 0")]
    public async Task TestCodeFixGeneratesConditionOfAccessor(string member, string accessor, string description, string condition)
    {
        string Source = CreateMemberSource($"<exception {{|#0:cref=\"System.ArgumentOutOfRangeException\"|}}{accessor}>{description}</exception>", member);
        string FixedSource = CreateMemberSource($"<precondition condition=\"{condition}\" cref=\"System.ArgumentOutOfRangeException\"{accessor}>{description}</precondition>", member);

        await AnalyzerVerifier.VerifyCodeFixAsync<ObsoleteExceptionTagAnalyzer, ObsoleteExceptionTagCodeFixProvider>(
            Source,
            FixedSource,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'exception' for 'ArgumentOutOfRangeException' is obsolete, use 'precondition' instead")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestCodeFixGeneratesConditionOfPrimaryConstructor()
    {
        const string Source = """
            namespace Sample;

            /// <summary>Reads files.</summary>
            /// <exception {|#0:cref="System.ArgumentNullException"|}><paramref name="path"/> is <see langword="null"/>.</exception>
            public class Reader(string path)
            {
                /// <summary>Gets the path.</summary>
                public string Path => path;
            }
            """;

        const string FixedSource = """
            namespace Sample;

            /// <summary>Reads files.</summary>
            /// <precondition condition="path is not null" cref="System.ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</precondition>
            public class Reader(string path)
            {
                /// <summary>Gets the path.</summary>
                public string Path => path;
            }
            """;

        await AnalyzerVerifier.VerifyCodeFixAsync<ObsoleteExceptionTagAnalyzer, ObsoleteExceptionTagCodeFixProvider>(
            Source,
            FixedSource,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'exception' for 'ArgumentNullException' is obsolete, use 'precondition' instead")).ConfigureAwait(false);
    }

    // The parameter of an extension block is the receiver of its members.
    [TestCase("<paramref name=\"s\"/> is <see langword=\"null\"/>.", "s is not null")]
    [TestCase("<paramref name=\"count\"/> is negative.", "count >= 0")]
    public async Task TestCodeFixGeneratesConditionOfExtensionMember(string description, string condition)
    {
        string Source = CreateExtensionSource($"<exception {{|#0:cref=\"System.ArgumentException\"|}}>{description}</exception>");
        string FixedSource = CreateExtensionSource($"<precondition condition=\"{condition}\" cref=\"System.ArgumentException\">{description}</precondition>");

        await AnalyzerVerifier.VerifyCodeFixAsync<ObsoleteExceptionTagAnalyzer, ObsoleteExceptionTagCodeFixProvider>(
            Source,
            FixedSource,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'exception' for 'ArgumentException' is obsolete, use 'precondition' instead")).ConfigureAwait(false);
    }

    // The compiler ignores a comment that is not well-formed XML, so the description cannot be read.
    [Test]
    public async Task TestCodeFixLeavesConditionEmptyInMalformedComment()
    {
        string Source = CreateTagSource("<exception {|#0:cref=\"System.ArgumentNullException\"|}><paramref name=\"x\"/> is <see langword=\"null\"/>.</exception> <b>");
        string FixedSource = CreateTagSource("<precondition condition=\"\" cref=\"System.ArgumentNullException\"><paramref name=\"x\"/> is <see langword=\"null\"/>.</precondition> <b>");

        await AnalyzerVerifier.VerifyCodeFixAsync<ObsoleteExceptionTagAnalyzer, ObsoleteExceptionTagCodeFixProvider>(
            Source,
            FixedSource,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'exception' for 'ArgumentNullException' is obsolete, use 'precondition' instead")).ConfigureAwait(false);
    }

    [TestCase("x is not null", "x is not null")]
    [TestCase("x >= 0 && x < 10", "x >= 0 &amp;&amp; x &lt; 10")]
    [TestCase("x != \"a\"", "x != &quot;a&quot;")]
    public void TestEscapeAttributeValue(string condition, string expected)
        => Assert.That(ExceptionCondition.EscapeAttributeValue(condition), Is.EqualTo(expected));

    private static string CreateMethodSource(string tag, string parameters) => $$"""
        namespace Sample;

        public static class Checks
        {
            /// <summary>Checks the values.</summary>
            /// {{tag}}
            public static void Check({{parameters}})
            {
            }
        }
        """;

    private static string CreateMemberSource(string tag, string member) => $$"""
        namespace Sample;

        public class Records
        {
            /// <summary>Gets or sets the records.</summary>
            /// {{tag}}
            {{member}}
        }
        """;

    private static string CreateExtensionSource(string tag) => $$"""
        namespace Sample;

        public static class Texts
        {
            extension(string s)
            {
                /// <summary>Repeats the text.</summary>
                /// {{tag}}
                public string Repeat(int count) => s;
            }
        }
        """;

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
