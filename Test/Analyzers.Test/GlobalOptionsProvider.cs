namespace CSharpV.Analyzers.Test;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

// Provides the same global options to every tree and file, for an analyzer run without the test framework.
internal sealed class GlobalOptionsProvider(AnalyzerConfigOptions globalOptions) : AnalyzerConfigOptionsProvider
{
    public override AnalyzerConfigOptions GlobalOptions { get; } = globalOptions;

    public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => GlobalOptions;

    public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => GlobalOptions;
}
