extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using NUnit.Framework;
using DocumentationModeAnalyzer = Analyzers::CSharpV.Analyzers.DocumentationModeAnalyzer;

[TestFixture]
internal sealed class DocumentationFileRequiredTests
{
    private const string Id = "CSV1004";
    private const string Source = """
        namespace Sample;

        /// <summary>Computes values.</summary>
        public static class Calculator
        {
            /// <summary>Computes the square of a value.</summary>
            public static int Square(int x) => x * x;
        }
        """;

    [TestCase(DocumentationMode.None)]
    [TestCase(DocumentationMode.Parse)]
    public async Task TestReportsOnceWithoutDocumentation(DocumentationMode documentationMode)
    {
        await AnalyzerVerifier.VerifyAsync<DocumentationModeAnalyzer>(
            Source,
            isCSharpV: true,
            documentationMode,
            AnalyzerVerifier.DiagnosticWithoutLocation(Id, "The C#V compiler checks contracts only if 'GenerateDocumentationFile' is set to 'true'")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestNotReportedWithDocumentation()
        => await AnalyzerVerifier.VerifyAsync<DocumentationModeAnalyzer>(Source, isCSharpV: true, DocumentationMode.Diagnose).ConfigureAwait(false);

    [TestCase(DocumentationMode.None)]
    [TestCase(DocumentationMode.Parse)]
    [TestCase(DocumentationMode.Diagnose)]
    public async Task TestNotReportedWithStandardCompiler(DocumentationMode documentationMode)
        => await AnalyzerVerifier.VerifyAsync<DocumentationModeAnalyzer>(Source, isCSharpV: false, documentationMode).ConfigureAwait(false);
}
