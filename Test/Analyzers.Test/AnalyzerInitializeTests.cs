extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis.Diagnostics;
using NUnit.Framework;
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

    private static IEnumerable<TestCaseData> GetAnalyzerCases()
        => typeof(ContractTagAnalyzer).Assembly.GetTypes()
                                      .Where(p => p.IsSubclassOf(typeof(DiagnosticAnalyzer)) && !p.IsAbstract)
                                      .Select(p => new TestCaseData(Activator.CreateInstance(p)).SetArgDisplayNames(p.Name));
}
