extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using CSharpV.CodeFixes;
using NUnit.Framework;
using ObsoleteExceptionTagAnalyzer = Analyzers::CSharpV.Analyzers.ObsoleteExceptionTagAnalyzer;

[TestFixture]
internal sealed class ProjectPatternsTests
{
    private const string Id = "CSV1000";
    private const string Message = "Tag 'exception' for 'ArgumentException' is obsolete, use 'precondition' instead";
    private const string PatternFilePath = $"/{ProjectPatterns.FileName}";
    private const string NullDescription = "<paramref name=\"x\"/> is <see langword=\"null\"/>.";
    private const string InvalidDescription = "<paramref name=\"x\"/> is not valid.";

    // A pattern file with a pattern that the default list does not have, with the quotes of the pattern escaped for JSON.
    private const string Version = "1.0";
    private const string Pattern = """<paramref name=\"|P1|\"/> is not valid.""";
    private const string Condition = "|P1|.IsValid";
    private const string PatternFile = $$"""{"FormatVersion":"{{Version}}","Patterns":[{"Pattern":"{{Pattern}}","Condition":"{{Condition}}"}]}""";

    // A pattern file whose only entry has a condition that is empty once trimmed.
    private const string BlankCondition = " ";
    private const string InvalidEntryFile = $$"""{"FormatVersion":"{{Version}}","Patterns":[{"Pattern":"{{Pattern}}","Condition":"{{BlankCondition}}"}]}""";

    // A JSON object without the required format version.
    private const string EmptyObject = "{}";

    [TestCase(PatternFilePath)]
    [TestCase("/Folder/csharpv.patterns.json")]
    public async Task TestPatternFileGeneratesCondition(string path)
        => await VerifyAsync(InvalidDescription, "x.IsValid", (path, PatternFile)).ConfigureAwait(false);

    [Test]
    public async Task TestPatternFileReplacesDefaultList()
        => await VerifyAsync(NullDescription, string.Empty, (PatternFilePath, PatternFile)).ConfigureAwait(false);

    // An invalid pattern file is ignored, and so is a valid pattern file with another name.
    [TestCase(PatternFilePath, EmptyObject)]
    [TestCase(PatternFilePath, InvalidEntryFile)]
    [TestCase("/Other.json", PatternFile)]
    public async Task TestDefaultListIsUsed(string path, string content)
        => await VerifyAsync(NullDescription, "x is not null", (path, content)).ConfigureAwait(false);

    private static async Task VerifyAsync(string description, string condition, (string Path, string Content) additionalFile)
    {
        string Source = CreateSource($"<exception {{|#0:cref=\"System.ArgumentException\"|}}>{description}</exception>");
        string FixedSource = CreateSource($"<precondition condition=\"{condition}\" cref=\"System.ArgumentException\">{description}</precondition>");

        await AnalyzerVerifier.VerifyCodeFixAsync<ObsoleteExceptionTagAnalyzer, ObsoleteExceptionTagCodeFixProvider>(
            Source,
            FixedSource,
            additionalFile,
            AnalyzerVerifier.Diagnostic(Id, 0, Message)).ConfigureAwait(false);
    }

    private static string CreateSource(string tag) => $$"""
        namespace Sample;

        public static class Checks
        {
            /// <summary>Checks the value.</summary>
            /// {{tag}}
            public static void Check(string x)
            {
            }
        }
        """;
}
