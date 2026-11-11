namespace CSharpV.Analyzers.Test;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Text;
using NUnit.Framework;

// Runs an analyzer on a compilation created by the C#V compiler, which this project references instead of Roslyn.
// It has the methods of the verifier of the Roslyn host that the test files of conditions use, so that these files run with both compilers.
internal static class AnalyzerVerifier
{
    private const string LocationStart = "{|#";
    private const string LocationEnd = "|}";
    private const char LocationSeparator = ':';
    private const string CSharpVPropertyName = "build_property.build_with_csharpv";
    private const string CSharpVPropertyValue = "true";
    private const string AssemblyName = "Sample";
    private const int NoLocation = -1;

    public static async Task VerifyAsync<TAnalyzer>(string source, bool isCSharpV, params DiagnosticResult[] expected)
        where TAnalyzer : DiagnosticAnalyzer, new()
        => await VerifyAsync<TAnalyzer>(source, ReferenceAssemblies.Default, isCSharpV, CultureInfo.InvariantCulture, expected).ConfigureAwait(false);

    public static async Task VerifyAsync<TAnalyzer>(string source, ReferenceAssemblies referenceAssemblies, bool isCSharpV, params DiagnosticResult[] expected)
        where TAnalyzer : DiagnosticAnalyzer, new()
        => await VerifyAsync<TAnalyzer>(source, referenceAssemblies, isCSharpV, CultureInfo.InvariantCulture, expected).ConfigureAwait(false);

    // Messages are checked in the given culture, and by default in the default language of the resources, English, whatever the language of the machine.
    public static async Task VerifyAsync<TAnalyzer>(string source, CultureInfo culture, params DiagnosticResult[] expected)
        where TAnalyzer : DiagnosticAnalyzer, new()
        => await VerifyAsync<TAnalyzer>(source, ReferenceAssemblies.Default, isCSharpV: true, culture, expected).ConfigureAwait(false);

    public static DiagnosticResult Diagnostic(string id, int location, string message)
        => new(id, location, message);

    private static async Task VerifyAsync<TAnalyzer>(string source, ReferenceAssemblies referenceAssemblies, bool isCSharpV, CultureInfo culture, DiagnosticResult[] expected)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        ArgumentNullException.ThrowIfNull(referenceAssemblies);

        string Code = ParseMarkup(source, out Dictionary<int, TextSpan> LocationTable);
        CSharpParseOptions ParseOptions = CSharpParseOptions.Default.WithDocumentationMode(DocumentationMode.Diagnose);
        SyntaxTree Tree = CSharpSyntaxTree.ParseText(Code, ParseOptions);
        CSharpCompilationOptions CompilationOptions = new(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true);
        CSharpCompilation Compilation = CSharpCompilation.Create(AssemblyName, [Tree], referenceAssemblies.References, CompilationOptions);

        Assert.That(Compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error && !IsInDocumentation(diagnostic)).Select(diagnostic => diagnostic.ToString()), Is.Empty);

        Dictionary<string, string> ValueTable = new(StringComparer.Ordinal);

        if (isCSharpV)
            ValueTable.Add(CSharpVPropertyName, CSharpVPropertyValue);

        AnalyzerOptions Options = new([], new GlobalOptionsProvider(new DictionaryOptions(ValueTable)));
        CompilationWithAnalyzers WithAnalyzers = Compilation.WithAnalyzers([new TAnalyzer()], Options);
        ImmutableArray<Diagnostic> DiagnosticList = await WithAnalyzers.GetAnalyzerDiagnosticsAsync().ConfigureAwait(false);

        Assert.That(DiagnosticList.Select(diagnostic => ToResult(diagnostic, LocationTable, culture)), Is.EquivalentTo(expected));
    }

    // The C#V compiler reports some invalid uses of result and old in the conditions of documentation comments, which the analyzer also reports.
    private static bool IsInDocumentation(Diagnostic diagnostic)
        => diagnostic.Location.SourceTree is SyntaxTree Tree &&
           Tree.GetRoot().FindToken(diagnostic.Location.SourceSpan.Start, findInsideTrivia: true).IsPartOfStructuredTrivia();

    // A diagnostic at a location that the source does not mark is shown with its span, so that the failure tells where it is.
    private static DiagnosticResult ToResult(Diagnostic diagnostic, Dictionary<int, TextSpan> locationTable, CultureInfo culture)
    {
        TextSpan Span = diagnostic.Location.SourceSpan;
        int Location = locationTable.Where(entry => entry.Value == Span).Select(entry => entry.Key).DefaultIfEmpty(NoLocation).First();
        string Message = diagnostic.GetMessage(culture);

        return new(diagnostic.Id, Location, Location == NoLocation ? $"{Message} {Span}" : Message);
    }

    // Removes the {|#n:text|} markers of the source, and records the span of each marked text.
    private static string ParseMarkup(string source, out Dictionary<int, TextSpan> locationTable)
    {
        StringBuilder Builder = new();
        int Position = 0;
        int Start;

        locationTable = [];

        while ((Start = source.IndexOf(LocationStart, Position, StringComparison.Ordinal)) >= 0)
        {
            int Separator = source.IndexOf(LocationSeparator, Start);
            int End = source.IndexOf(LocationEnd, Separator, StringComparison.Ordinal);
            int Index = int.Parse(source.AsSpan(Start + LocationStart.Length, Separator - Start - LocationStart.Length), CultureInfo.InvariantCulture);

            _ = Builder.Append(source, Position, Start - Position);
            int SpanStart = Builder.Length;
            _ = Builder.Append(source, Separator + 1, End - Separator - 1);
            locationTable.Add(Index, TextSpan.FromBounds(SpanStart, Builder.Length));
            Position = End + LocationEnd.Length;
        }

        _ = Builder.Append(source, Position, source.Length - Position);
        return Builder.ToString();
    }
}
