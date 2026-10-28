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
}
