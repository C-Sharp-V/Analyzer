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

    [Test]
    public async Task TestIgnoresConstructor()
    {
        const string Source = """
            namespace Sample;

            public class Reader
            {
                /// <summary>Initializes a new instance of the <see cref="Reader"/> class.</summary>
                /// <exception cref="System.ArgumentNullException">path must not be null.</exception>
                public Reader(string path)
                {
                }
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
                /// <precondition condition="" exception="System.ArgumentNullException"/>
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
                /// <precondition condition="" exception="System.ArgumentNullException">x must not be null.</precondition>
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
                /// <precondition condition="" exception="System.ArgumentNullException"/>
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
                /// <precondition condition="" exception="InvalidValueException{T}">x is invalid.</precondition>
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
                /// <precondition condition="" exception="System.ArgumentNullException">
                /// x must not be null.
                /// </precondition>
                /// <precondition condition="" exception="System.ArgumentException">y must not be empty.</precondition>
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
}
