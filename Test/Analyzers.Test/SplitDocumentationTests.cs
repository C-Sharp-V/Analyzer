extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using CSharpV.CodeFixes;
using NUnit.Framework;
using ContractTagOrderAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagOrderAnalyzer;
using UndocumentedExceptionAnalyzer = Analyzers::CSharpV.Analyzers.UndocumentedExceptionAnalyzer;
using UnthrownExceptionAnalyzer = Analyzers::CSharpV.Analyzers.UnthrownExceptionAnalyzer;

[TestFixture]
internal sealed class SplitDocumentationTests
{
    private const string ExceptionPiece = "/// <exception cref=\"System.IO.IOException\">The file cannot be read.</exception>";
    private const string SummaryPiece = "/// <summary>Reads a file.</summary>";

    // As the compiler does, only the last pieces that nothing but white space separates are used.
    [TestCase("// Plain.")]
    [TestCase("/* Plain. */")]
    [TestCase("#pragma warning disable CS0168")]
    [TestCase("#region Reading\r\n#endregion")]
    [TestCase("#if NEVER\r\n#endif")]
    public async Task TestIgnoresDocumentationBeforeOtherTrivia(string separator)
    {
        string ThrowingSource = CreateSource(ExceptionPiece, separator, SummaryPiece, "{|#0:throw new System.IO.IOException();|}");
        string EmptySource = CreateSource(ExceptionPiece, separator, SummaryPiece, string.Empty);

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            ThrowingSource,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV1001", 0, "Method 'Read' may throw 'IOException', which is not documented")).ConfigureAwait(false);
        await AnalyzerVerifier.VerifyAsync<UnthrownExceptionAnalyzer>(EmptySource, isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase(SummaryPiece)]
    [TestCase("/** <summary>Reads a file.</summary> */")]
    [TestCase(SummaryPiece + "\r\n    // Plain.")]
    public async Task TestUsesDocumentationSeparatedByWhiteSpace(string lastPiece)
    {
        string Source = CreateSource(ExceptionPiece, string.Empty, lastPiece, "throw new System.IO.IOException();");

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // The order is checked across the pieces, but moving a tag from one to another is left to the developer.
    [Test]
    public async Task TestReportsOrderAcrossPieces()
    {
        const string EditorConfig = "root = true\n";
        string Source = CreateSource("/// <postcondition condition=\"true\">Done.</postcondition>", string.Empty, "/// <{|#0:precondition|} condition=\"true\" cref=\"System.ArgumentException\">Valid.</precondition>", string.Empty);

        await AnalyzerVerifier.VerifyEditorConfigNoCodeFixAsync<ContractTagOrderAnalyzer, ContractTagOrderCodeFixProvider>(
            Source,
            EditorConfig,
            AnalyzerVerifier.InfoDiagnostic("CSV2100", 0, "Tag 'precondition' should be placed before tag 'postcondition'")).ConfigureAwait(false);
    }

    private static string CreateSource(string firstPiece, string separator, string lastPiece, string body) => $$"""
        namespace Sample;

        public static class Files
        {
            {{firstPiece}}
        {{separator}}
            {{lastPiece}}
            public static void Read()
            {
                {{body}}
            }
        }
        """;
}
