extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CSharpV.Cawd.Analyzer;
using CSharpV.Cawd.Interface;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using NUnit.Framework;
using CodeContractAnalyzer = Analyzers::CSharpV.Analyzers.CodeContractAnalyzer;

[TestFixture]
internal sealed class CodeContractErrorTests
{
    private const string Id = "CSV3000";
    private const string ErrorId = "CAWD9001";
    private const string ErrorMessage = "A postcondition might not hold.";
    private const string DiagnosticMessage = "CAWD9001: A postcondition might not hold.";
    private const string SourcePath = @"C:\CSharpV.Analyzers.Test\Missing\Calculator.cs";
    private const string OtherSourcePath = @"C:\CSharpV.Analyzers.Test\Missing\Other.cs";
    private const string GeneratedSourcePath = @"C:\CSharpV.Analyzers.Test\Missing\Calculator.g.cs";
    private const string Source = """
        namespace Sample;

        public static class Calculator
        {
            public static int Square(int x) => x * x;
        }
        """;
    private const string OtherSource = """
        namespace Sample;

        public static class Other
        {
            public static int Cube(int x) => x * x * x;
        }
        """;

    private static TimeSpan VerificationTimeout { get; } = TimeSpan.FromSeconds(60);

    [Test]
    public async Task TestReportsError()
    {
        SyntaxTree Tree = CSharpSyntaxTree.ParseText(Source, path: SourcePath);
        VerificationError Error = CreateError(Tree, "Square");

        ImmutableArray<Diagnostic> DiagnosticList = await GetDiagnosticsAsync([Tree], [Error]).ConfigureAwait(false);

        Assert.That(DiagnosticList, Has.Length.EqualTo(1));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(DiagnosticList[0].Id, Is.EqualTo(Id));
        Assert.That(DiagnosticList[0].GetMessage(CultureInfo.InvariantCulture), Is.EqualTo(DiagnosticMessage));
        Assert.That(DiagnosticList[0].Location, Is.EqualTo(Error.Location));
        Assert.That(DiagnosticList[0].AdditionalLocations, Is.Empty);
    }

    [TestCase(DiagnosticSeverity.Error)]
    [TestCase(DiagnosticSeverity.Warning)]
    public async Task TestSeverityIsWarning(DiagnosticSeverity severity)
    {
        SyntaxTree Tree = CSharpSyntaxTree.ParseText(Source, path: SourcePath);
        VerificationError Error = CreateError(Tree, "Square") with { Severity = severity };

        ImmutableArray<Diagnostic> DiagnosticList = await GetDiagnosticsAsync([Tree], [Error]).ConfigureAwait(false);

        Assert.That(DiagnosticList.Select(p => p.Severity), Is.EqualTo([DiagnosticSeverity.Warning]));
    }

    [Test]
    public async Task TestReportsAdditionalLocations()
    {
        SyntaxTree Tree = CSharpSyntaxTree.ParseText(Source, path: SourcePath);
        SyntaxTree OtherTree = CSharpSyntaxTree.ParseText(OtherSource, path: OtherSourcePath);
        ImmutableArray<Location> LocationList = [CreateLocation(Tree, "Calculator"), CreateLocation(OtherTree, "Cube")];
        VerificationError Error = CreateError(Tree, "Square") with { AdditionalLocations = LocationList };

        ImmutableArray<Diagnostic> DiagnosticList = await GetDiagnosticsAsync([Tree, OtherTree], [Error]).ConfigureAwait(false);

        Assert.That(DiagnosticList, Has.Length.EqualTo(1));
        Assert.That(DiagnosticList[0].AdditionalLocations, Is.EqualTo(LocationList));
    }

    [Test]
    public async Task TestReportsErrorsOfEveryFile()
    {
        SyntaxTree Tree = CSharpSyntaxTree.ParseText(Source, path: SourcePath);
        SyntaxTree OtherTree = CSharpSyntaxTree.ParseText(OtherSource, path: OtherSourcePath);
        VerificationError[] ErrorList = [CreateError(Tree, "Calculator"), CreateError(Tree, "Square"), CreateError(OtherTree, "Cube")];

        ImmutableArray<Diagnostic> DiagnosticList = await GetDiagnosticsAsync([Tree, OtherTree], ErrorList).ConfigureAwait(false);

        Assert.That(DiagnosticList.Select(p => p.Location), Is.EquivalentTo(ErrorList.Select(p => p.Location)));
    }

    [Test]
    public async Task TestReportsErrorInGeneratedCode()
    {
        SyntaxTree Tree = CSharpSyntaxTree.ParseText(Source, path: GeneratedSourcePath);
        VerificationError Error = CreateError(Tree, "Square");

        ImmutableArray<Diagnostic> DiagnosticList = await GetDiagnosticsAsync([Tree], [Error]).ConfigureAwait(false);

        Assert.That(DiagnosticList.Select(p => p.Location), Is.EqualTo([Error.Location]));
    }

    [Test]
    public async Task TestReportsNothingWithoutError()
    {
        SyntaxTree Tree = CSharpSyntaxTree.ParseText(Source, path: SourcePath);

        ImmutableArray<Diagnostic> DiagnosticList = await GetDiagnosticsAsync([Tree], []).ConfigureAwait(false);

        Assert.That(DiagnosticList, Is.Empty);
    }

    [Test]
    public async Task TestOpensVerificationWithCompilationAndOptions()
    {
        const string TriggerPath = @"C:\CSharpV.Analyzers.Test\Missing\cawd.trigger";
        CSharpCompilation Compilation = CreateCompilation([CSharpSyntaxTree.ParseText(Source, path: SourcePath)]);
        AnalyzerOptions Options = new([new TestAdditionalText(TriggerPath)]);
        List<string?> AssemblyNameList = [];
        List<string> PathList = [];

        CodeContractAnalyzer Analyzer = new((compilation, options) =>
        {
            AssemblyNameList.Add(compilation.AssemblyName);
            PathList.AddRange(options.AdditionalFiles.Select(p => p.Path));
            return _ => [];
        });

        _ = await Compilation.WithAnalyzers([Analyzer], Options).GetAnalyzerDiagnosticsAsync().ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(AssemblyNameList, Is.EqualTo([Compilation.AssemblyName]));
        Assert.That(PathList, Is.EqualTo([TriggerPath]));
    }

    [Test]
    public async Task TestReportsNothingWithoutVerificationPackage()
    {
        CSharpCompilation Compilation = CreateCompilation([CSharpSyntaxTree.ParseText(Source, path: SourcePath)]);

        ImmutableArray<Diagnostic> DiagnosticList = await Compilation.WithAnalyzers([new CodeContractAnalyzer()]).GetAnalyzerDiagnosticsAsync().ConfigureAwait(false);

        Assert.That(DiagnosticList, Is.Empty);
    }

    // Uses the pipes of the CAWD compiler, so it is skipped if one is running. It lasts as long as the inactivity timeout of the CAWD analyzer.
    [Test]
    public async Task TestReportsErrorOfCompiler()
    {
        const string ProjectPath = @"C:\CSharpV.Analyzers.Test\Missing\Calculator.csproj";
        SyntaxTree Tree = CSharpSyntaxTree.ParseText(Source, path: SourcePath);
        Location ErrorLocation = CreateLocation(Tree, "Square");
        SourceSpan Span = SourceSpan.Empty with { FilePath = SourcePath, Span = ErrorLocation.SourceSpan };
        VerificationDiagnostic Error = VerificationDiagnostic.Empty with { Id = ErrorId, Severity = DiagnosticSeverity.Error, Message = ErrorMessage, Location = Span };
        VerificationResult Result = VerificationResult.Empty with { Status = VerificationStatus.VerificationErrors, Diagnostics = [Error] };
        CSharpCompilation Compilation = CreateCompilation([Tree]);
        AnalyzerOptions Options = CreateVerificationOptions(ProjectPath);

        using FakeCompiler Compiler = new(ProjectPath, Result);
        using CancellationTokenSource TimeoutSource = new(VerificationTimeout);

        if (!Compiler.IsOwner)
            Assert.Ignore("A CAWD compiler is running.");

        Task AnswerTask = Compiler.AnswerAsync(TimeoutSource.Token);
        ImmutableArray<Diagnostic> FirstList = await Compilation.WithAnalyzers([new CodeContractAnalyzer()], Options).GetAnalyzerDiagnosticsAsync().ConfigureAwait(false);
        await AnswerTask.ConfigureAwait(false);
        ImmutableArray<Diagnostic> SecondList = await Compilation.WithAnalyzers([new CodeContractAnalyzer()], Options).GetAnalyzerDiagnosticsAsync().ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(FirstList, Is.Empty);
        Assert.That(SecondList.Select(p => p.GetMessage(CultureInfo.InvariantCulture)), Is.EqualTo([DiagnosticMessage]));
        Assert.That(SecondList.Select(p => p.Location), Is.EqualTo([ErrorLocation]));
    }

    private static AnalyzerOptions CreateVerificationOptions(string projectPath)
    {
        DictionaryOptions GlobalOptions = new(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["build_property.CawdCompilerPath"] = @"C:\CSharpV.Analyzers.Test\Missing\CawdCompiler.exe",
            ["build_property.MSBuildProjectFullPath"] = projectPath,
            ["build_property.IntermediateOutputPath"] = @"obj\x64\Debug\net10.0\",
        });

        return new AnalyzerOptions([new TestAdditionalText(@"C:\CSharpV.Analyzers.Test\Missing\obj\x64\Debug\net10.0\cawd.trigger")], new GlobalOptionsProvider(GlobalOptions));
    }

    private static async Task<ImmutableArray<Diagnostic>> GetDiagnosticsAsync(IEnumerable<SyntaxTree> trees, IReadOnlyCollection<VerificationError> errors)
    {
        CodeContractAnalyzer Analyzer = new((_, _) => tree => [.. errors.Where(p => p.Location.SourceTree == tree)]);

        return await CreateCompilation(trees).WithAnalyzers([Analyzer]).GetAnalyzerDiagnosticsAsync().ConfigureAwait(false);
    }

    private static CSharpCompilation CreateCompilation(IEnumerable<SyntaxTree> trees)
        => CSharpCompilation.Create("CodeContractErrorTests", trees, [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)], new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    private static VerificationError CreateError(SyntaxTree tree, string word)
        => new() { Id = ErrorId, Severity = DiagnosticSeverity.Error, Message = ErrorMessage, Location = CreateLocation(tree, word) };

    private static Location CreateLocation(SyntaxTree tree, string word)
        => Location.Create(tree, new TextSpan(tree.ToString().IndexOf(word, StringComparison.Ordinal), word.Length));
}
