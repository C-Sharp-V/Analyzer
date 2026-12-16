extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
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

    // A project without source files has no syntax tree whose options tell whether documentation is parsed. The test
    // framework requires a source file, so the analyzer runs directly on an empty compilation.
    [Test]
    public async Task TestNotReportedWithoutSourceFiles()
    {
        CSharpCompilation Compilation = CSharpCompilation.Create("Empty", syntaxTrees: [], references: [], new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        DictionaryOptions GlobalOptions = new(new Dictionary<string, string>(StringComparer.Ordinal) { ["build_property.build_with_csharpv"] = "true" });
        AnalyzerOptions Options = new([], new GlobalOptionsProvider(GlobalOptions));
        CompilationWithAnalyzers WithAnalyzers = Compilation.WithAnalyzers([new DocumentationModeAnalyzer()], Options);

        ImmutableArray<Diagnostic> DiagnosticList = await WithAnalyzers.GetAllDiagnosticsAsync().ConfigureAwait(false);

        Assert.That(DiagnosticList, Is.Empty);
    }

    // The property that the C#V compiler sets is ignored if its value is not true.
    [Test]
    public async Task TestNotReportedWithPropertySetToFalse()
    {
        SyntaxTree Tree = CSharpSyntaxTree.ParseText(Source, new CSharpParseOptions(documentationMode: DocumentationMode.None));
        CSharpCompilation Compilation = CSharpCompilation.Create("Sample", syntaxTrees: [Tree], references: [], new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        DictionaryOptions GlobalOptions = new(new Dictionary<string, string>(StringComparer.Ordinal) { ["build_property.build_with_csharpv"] = "false" });
        AnalyzerOptions Options = new([], new GlobalOptionsProvider(GlobalOptions));
        CompilationWithAnalyzers WithAnalyzers = Compilation.WithAnalyzers([new DocumentationModeAnalyzer()], Options);

        ImmutableArray<Diagnostic> DiagnosticList = await WithAnalyzers.GetAnalyzerDiagnosticsAsync().ConfigureAwait(false);

        Assert.That(DiagnosticList, Is.Empty);
    }

    [TestCase(DocumentationMode.None)]
    [TestCase(DocumentationMode.Parse)]
    [TestCase(DocumentationMode.Diagnose)]
    public async Task TestNotReportedWithStandardCompiler(DocumentationMode documentationMode)
        => await AnalyzerVerifier.VerifyAsync<DocumentationModeAnalyzer>(Source, isCSharpV: false, documentationMode).ConfigureAwait(false);
}
