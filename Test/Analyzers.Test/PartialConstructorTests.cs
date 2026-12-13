extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;
using NoThrowViolationAnalyzer = Analyzers::CSharpV.Analyzers.NoThrowViolationAnalyzer;
using ObsoleteExceptionTagAnalyzer = Analyzers::CSharpV.Analyzers.ObsoleteExceptionTagAnalyzer;
using UndocumentedExceptionAnalyzer = Analyzers::CSharpV.Analyzers.UndocumentedExceptionAnalyzer;
using UnthrownExceptionAnalyzer = Analyzers::CSharpV.Analyzers.UnthrownExceptionAnalyzer;

[TestFixture]
internal sealed class PartialConstructorTests
{
    // The documentation of a partial constructor is on its definition, and the code in its implementation.
    [Test]
    public async Task TestReportsUndocumentedException()
    {
        const string Source = """
            namespace Sample;

            public partial class Reader
            {
                /// <summary>Creates a reader.</summary>
                public partial Reader(string path);

                public partial Reader(string path)
                {
                    {|#0:throw new System.IO.IOException(path);|}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            LanguageVersion.Preview,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV1001", 0, "Constructor 'Reader' may throw 'IOException', which is not documented")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsNoThrowViolation()
    {
        const string Source = """
            namespace Sample;

            public partial class Reader
            {
                /// <nothrow/>
                public partial Reader(string path);

                public partial Reader(string path)
                {
                    {|#0:throw new System.IO.IOException(path);|}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(
            Source,
            LanguageVersion.Preview,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV1005", 0, "Constructor 'Reader' is declared not to throw, but may throw 'IOException'")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsObsoleteTag()
    {
        const string Source = """
            namespace Sample;

            public partial class Reader
            {
                /// <exception {|#0:cref="System.ArgumentException"|}>The path is not valid.</exception>
                public partial Reader(string path);
            }
            """;
        const string OtherSource = """
            namespace Sample;

            public partial class Reader
            {
                public partial Reader(string path)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ObsoleteExceptionTagAnalyzer>(
            Source,
            OtherSource,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic("CSV1000", 0, "Tag 'exception' for 'ArgumentException' is obsolete, use 'precondition' instead")).ConfigureAwait(false);
    }

    [TestCase("public partial Reader(string path) { }")]
    [TestCase("public partial Reader(string path) : this(1) { }")]
    public async Task TestReportsUnthrownException(string implementation)
    {
        string Source = CreateSource("{|#0:cref=\"System.IO.IOException\"|}", implementation);

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(
            Source,
            LanguageVersion.Preview,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV1002", 0, "Constructor 'Reader' documents 'IOException', which it cannot throw")).ConfigureAwait(false);
    }

    [TestCase("public partial Reader(string path) => throw new System.IO.IOException(path);")]
    [TestCase("public partial Reader(string path) : this(Read(path)) { }")]
    public async Task TestIgnoresThrownException(string implementation)
    {
        string Source = CreateSource("cref=\"System.IO.IOException\"", implementation);

        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(Source, LanguageVersion.Preview, isCSharpV: false).ConfigureAwait(false);
    }

    private static string CreateSource(string attribute, string implementation) => $$"""
        namespace Sample;

        public partial struct Reader
        {
            /// <exception {{attribute}}>The file cannot be read.</exception>
            public partial Reader(string path);

            {{implementation}}

            private Reader(int count)
            {
            }

            private static int Read(string path) => throw new System.IO.IOException(path);
        }
        """;
}
