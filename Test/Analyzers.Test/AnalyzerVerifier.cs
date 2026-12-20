namespace CSharpV.Analyzers.Test;

using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

internal static class AnalyzerVerifier
{
    public const string CSharpVConfigPath = "/.globalconfig";
    public const string EditorConfigPath = "/.editorconfig";
    public const string CSharpVConfig = "is_global = true\nbuild_property.build_with_csharpv = true\n";

    public static async Task VerifyAsync<TAnalyzer>(string source, bool isCSharpV, params DiagnosticResult[] expected)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> Test = CreateAnalyzerTest<TAnalyzer>(source, isCSharpV, DocumentationMode.Diagnose);

        Test.ExpectedDiagnostics.AddRange(expected);
        await Test.RunAsync().ConfigureAwait(false);
    }

    public static async Task VerifyAsync<TAnalyzer>(string source, string otherSource, bool isCSharpV, params DiagnosticResult[] expected)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> Test = CreateAnalyzerTest<TAnalyzer>(source, isCSharpV, DocumentationMode.Diagnose);

        Test.TestState.Sources.Add(otherSource);
        Test.ExpectedDiagnostics.AddRange(expected);
        await Test.RunAsync().ConfigureAwait(false);
    }

    public static async Task VerifyAsync<TAnalyzer>(string source, bool isCSharpV, DocumentationMode documentationMode, params DiagnosticResult[] expected)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> Test = CreateAnalyzerTest<TAnalyzer>(source, isCSharpV, documentationMode);

        Test.ExpectedDiagnostics.AddRange(expected);
        await Test.RunAsync().ConfigureAwait(false);
    }

    public static async Task VerifyAsync<TAnalyzer>(string source, IEnumerable<MetadataReference> references, bool isCSharpV, params DiagnosticResult[] expected)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> Test = CreateAnalyzerTest<TAnalyzer>(source, isCSharpV, DocumentationMode.Diagnose);

        Test.TestState.AdditionalReferences.AddRange(references);
        Test.ExpectedDiagnostics.AddRange(expected);
        await Test.RunAsync().ConfigureAwait(false);
    }

    public static async Task VerifyAsync<TAnalyzer>(string source, ReferenceAssemblies referenceAssemblies, bool isCSharpV, params DiagnosticResult[] expected)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> Test = CreateAnalyzerTest<TAnalyzer>(source, isCSharpV, DocumentationMode.Diagnose);

        Test.ReferenceAssemblies = referenceAssemblies;
        Test.ExpectedDiagnostics.AddRange(expected);
        await Test.RunAsync().ConfigureAwait(false);
    }

    public static async Task VerifyAsync<TAnalyzer>(string source, LanguageVersion languageVersion, bool isCSharpV, params DiagnosticResult[] expected)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> Test = CreateAnalyzerTest<TAnalyzer>(source, isCSharpV, DocumentationMode.Diagnose);

        Test.SolutionTransforms.Add((solution, projectId) => WithLanguageVersion(solution, projectId, languageVersion));
        Test.ExpectedDiagnostics.AddRange(expected);
        await Test.RunAsync().ConfigureAwait(false);
    }

    public static async Task VerifyWarningsAsErrorsAsync<TAnalyzer>(string source, bool isCSharpV, params DiagnosticResult[] expected)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> Test = CreateAnalyzerTest<TAnalyzer>(source, isCSharpV, DocumentationMode.Diagnose);

        Test.SolutionTransforms.Add(WithWarningsAsErrors);
        Test.ExpectedDiagnostics.AddRange(expected);
        await Test.RunAsync().ConfigureAwait(false);
    }

#if ROSLYN_5_12
    public static async Task VerifyAsync<TAnalyzer>(string source, string otherSource, LanguageVersion languageVersion, bool isCSharpV, params DiagnosticResult[] expected)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> Test = CreateAnalyzerTest<TAnalyzer>(source, isCSharpV, DocumentationMode.Diagnose);

        Test.TestState.Sources.Add(otherSource);
        Test.SolutionTransforms.Add((solution, projectId) => WithLanguageVersion(solution, projectId, languageVersion));
        Test.ExpectedDiagnostics.AddRange(expected);
        await Test.RunAsync().ConfigureAwait(false);
    }
#endif

    public static async Task VerifyCodeFixAsync<TAnalyzer, TCodeFix>(string source, string fixedSource, bool isCSharpV, params DiagnosticResult[] expected)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TCodeFix : CodeFixProvider, new()
    {
        CSharpCodeFixTest<TAnalyzer, TCodeFix, DefaultVerifier> Test = new()
        {
            TestCode = source,
            FixedCode = fixedSource,
            ReferenceAssemblies = ReferenceAssemblies.Net.Net80,
        };

        if (isCSharpV)
            Test.TestState.AnalyzerConfigFiles.Add((CSharpVConfigPath, CSharpVConfig));

        Test.ExpectedDiagnostics.AddRange(expected);
        await Test.RunAsync().ConfigureAwait(false);
    }

    public static async Task VerifyCodeFixAsync<TAnalyzer, TCodeFix>(string source, string fixedSource, (string Path, string Content) additionalFile, params DiagnosticResult[] expected)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TCodeFix : CodeFixProvider, new()
    {
        CSharpCodeFixTest<TAnalyzer, TCodeFix, DefaultVerifier> Test = new()
        {
            TestCode = source,
            FixedCode = fixedSource,
            ReferenceAssemblies = ReferenceAssemblies.Net.Net80,
        };

        Test.TestState.AnalyzerConfigFiles.Add((CSharpVConfigPath, CSharpVConfig));
        Test.TestState.AdditionalFiles.Add(additionalFile);
        Test.ExpectedDiagnostics.AddRange(expected);
        await Test.RunAsync().ConfigureAwait(false);
    }

    public static async Task VerifyEditorConfigAsync<TAnalyzer>(string source, string editorConfig, params DiagnosticResult[] expected)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> Test = CreateAnalyzerTest<TAnalyzer>(source, isCSharpV: false, DocumentationMode.Diagnose);

        Test.TestState.AnalyzerConfigFiles.Add((EditorConfigPath, editorConfig));
        Test.ExpectedDiagnostics.AddRange(expected);
        await Test.RunAsync().ConfigureAwait(false);
    }

    public static async Task VerifyEditorConfigCodeFixAsync<TAnalyzer, TCodeFix>(string source, string fixedSource, string editorConfig, params DiagnosticResult[] expected)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TCodeFix : CodeFixProvider, new()
    {
        CSharpCodeFixTest<TAnalyzer, TCodeFix, DefaultVerifier> Test = new()
        {
            TestCode = source,
            FixedCode = fixedSource,
            ReferenceAssemblies = ReferenceAssemblies.Net.Net80,
        };

        Test.TestState.AnalyzerConfigFiles.Add((EditorConfigPath, editorConfig));
        Test.ExpectedDiagnostics.AddRange(expected);
        await Test.RunAsync().ConfigureAwait(false);
    }

    // The fixed code is the code itself, with the same diagnostics. Without fixed code, the code fix provider would not run at all.
    public static async Task VerifyEditorConfigNoCodeFixAsync<TAnalyzer, TCodeFix>(string source, string editorConfig, params DiagnosticResult[] expected)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TCodeFix : CodeFixProvider, new()
        => await VerifyNoCodeFixAsync<TAnalyzer, TCodeFix>(source, EditorConfigPath, editorConfig, expected).ConfigureAwait(false);

    public static async Task VerifyNoCodeFixAsync<TAnalyzer, TCodeFix>(string source, string configPath, string config, params DiagnosticResult[] expected)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TCodeFix : CodeFixProvider, new()
    {
        CSharpCodeFixTest<TAnalyzer, TCodeFix, DefaultVerifier> Test = new()
        {
            TestCode = source,
            FixedCode = source,
            ReferenceAssemblies = ReferenceAssemblies.Net.Net80,
        };

        Test.TestState.AnalyzerConfigFiles.Add((configPath, config));
        Test.ExpectedDiagnostics.AddRange(expected);
        Test.FixedState.MarkupHandling = MarkupMode.Allow;
        Test.FixedState.ExpectedDiagnostics.AddRange(expected);
        await Test.RunAsync().ConfigureAwait(false);
    }

    public static DiagnosticResult InfoDiagnostic(string id, int location, string message)
        => new DiagnosticResult(id, DiagnosticSeverity.Info).WithLocation(location).WithMessage(message);

    public static DiagnosticResult Diagnostic(string id, int location, string message)
        => new DiagnosticResult(id, DiagnosticSeverity.Warning).WithLocation(location).WithMessage(message);

    public static DiagnosticResult DiagnosticWithoutLocation(string id, string message)
        => new DiagnosticResult(id, DiagnosticSeverity.Warning).WithMessage(message);

    private static CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> CreateAnalyzerTest<TAnalyzer>(string source, bool isCSharpV, DocumentationMode documentationMode)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> Test = new()
        {
            TestCode = source,
            ReferenceAssemblies = ReferenceAssemblies.Net.Net80,
        };

        if (isCSharpV)
            Test.TestState.AnalyzerConfigFiles.Add((CSharpVConfigPath, CSharpVConfig));

        Test.SolutionTransforms.Add((solution, projectId) => WithDocumentationMode(solution, projectId, documentationMode));
        Test.SolutionTransforms.Add(WithUnsafeCode);
        return Test;
    }

    // Unsafe code is allowed so that tests can use pointers and function pointers. It changes nothing for code that uses neither.
    private static Solution WithUnsafeCode(Solution solution, ProjectId projectId)
        => solution.GetProject(projectId)?.CompilationOptions is CSharpCompilationOptions Options
            ? solution.WithProjectCompilationOptions(projectId, Options.WithAllowUnsafe(true))
            : solution;

    private static Solution WithDocumentationMode(Solution solution, ProjectId projectId, DocumentationMode documentationMode)
        => solution.GetProject(projectId)?.ParseOptions is ParseOptions Options
            ? solution.WithProjectParseOptions(projectId, Options.WithDocumentationMode(documentationMode))
            : solution;

    private static Solution WithWarningsAsErrors(Solution solution, ProjectId projectId)
        => solution.GetProject(projectId)?.CompilationOptions is CompilationOptions Options
            ? solution.WithProjectCompilationOptions(projectId, Options.WithGeneralDiagnosticOption(ReportDiagnostic.Error))
            : solution;

    private static Solution WithLanguageVersion(Solution solution, ProjectId projectId, LanguageVersion languageVersion)
        => solution.GetProject(projectId)?.ParseOptions is CSharpParseOptions Options
            ? solution.WithProjectParseOptions(projectId, Options.WithLanguageVersion(languageVersion))
            : solution;
}
