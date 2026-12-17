extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis.Diagnostics;
using NUnit.Framework;
using CodeContractAnalyzer = Analyzers::CSharpV.Analyzers.CodeContractAnalyzer;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class AnalyzerInitializeTests
{
    [TestCaseSource(nameof(GetAnalyzerCases))]
    public void TestInitializeThrowsWithNullContext(DiagnosticAnalyzer analyzer)
    {
        ArgumentNullException.ThrowIfNull(analyzer);

        AnalysisContext NullContext = Sample.CreateNull<AnalysisContext>();

        Assert.That(() => analyzer.Initialize(NullContext), Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("context"));
    }

    // The errors of the CAWD builder are reported in generated code too, as during a build. The other analyzers skip generated code.
    [TestCaseSource(nameof(GetAnalyzerCases))]
    public void TestInitializeConfiguresExecution(DiagnosticAnalyzer analyzer)
    {
        ArgumentNullException.ThrowIfNull(analyzer);

        RecordingAnalysisContext Context = new();
        GeneratedCodeAnalysisFlags ExpectedFlags = analyzer is CodeContractAnalyzer ? GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics : GeneratedCodeAnalysisFlags.None;

        analyzer.Initialize(Context);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Context.IsConcurrentExecutionEnabled, Is.True);
        Assert.That(Context.GeneratedCodeAnalysisFlags, Is.EqualTo(ExpectedFlags));
    }

    private static IEnumerable<TestCaseData> GetAnalyzerCases()
        => typeof(ContractTagAnalyzer).Assembly.GetTypes()
                                      .Where(p => p.IsSubclassOf(typeof(DiagnosticAnalyzer)) && !p.IsAbstract)
                                      .Select(p => new TestCaseData(Activator.CreateInstance(p)).SetArgDisplayNames(p.Name));
}
