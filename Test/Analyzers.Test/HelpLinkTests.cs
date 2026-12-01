extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class HelpLinkTests
{
    private const string HelpLinkBase = "https://github.com/C-Sharp-V/Analyzer/blob/master/Doc/";
    private const string SolutionFileName = "Analyzer.slnx";
    private const string DocFolderName = "Doc";

    [Test]
    public void TestAllDescriptorsAreFound()
    {
        string[] ExpectedIdList = ["CSV1000", "CSV1001", "CSV1002", "CSV1003", "CSV1004", "CSV1005", "CSV2000", "CSV2001", "CSV2002", "CSV2003", "CSV2004", "CSV2005", "CSV2006", "CSV2007", "CSV2008", "CSV2009", "CSV2010", "CSV2011", "CSV2012", "CSV2013", "CSV2014", "CSV2015", "CSV2016", "CSV2100", "CSV3000"];
        List<string> IdList = [.. GetDescriptors().Select(p => p.Id).Order(StringComparer.Ordinal)];

        Assert.That(IdList, Is.EqualTo(ExpectedIdList));
    }

    [TestCaseSource(nameof(GetDescriptorCases))]
    public void TestHelpLinkUri(DiagnosticDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);

        Assert.That(descriptor.HelpLinkUri, Is.EqualTo($"{HelpLinkBase}{descriptor.Id}.md"));
    }

    [TestCaseSource(nameof(GetDescriptorCases))]
    public void TestHelpPageExists(DiagnosticDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);

        string PagePath = Path.Combine(GetDocFolder(), $"{descriptor.Id}.md");

        Assert.That(PagePath, Does.Exist);
    }

    private static IEnumerable<TestCaseData> GetDescriptorCases()
        => GetDescriptors().Select(p => new TestCaseData(p).SetArgDisplayNames(p.Id));

    private static IEnumerable<DiagnosticDescriptor> GetDescriptors()
    {
        foreach (Type AnalyzerType in typeof(ContractTagAnalyzer).Assembly.GetTypes())
            if (AnalyzerType.IsSubclassOf(typeof(DiagnosticAnalyzer)) && !AnalyzerType.IsAbstract && Activator.CreateInstance(AnalyzerType) is DiagnosticAnalyzer Analyzer)
                foreach (DiagnosticDescriptor Descriptor in Analyzer.SupportedDiagnostics)
                    yield return Descriptor;
    }

    private static string GetDocFolder()
    {
        for (DirectoryInfo? Folder = new(TestContext.CurrentContext.TestDirectory); Folder is not null; Folder = Folder.Parent)
            if (File.Exists(Path.Combine(Folder.FullName, SolutionFileName)))
                return Path.Combine(Folder.FullName, DocFolderName);

        Assert.Fail($"The folder of {SolutionFileName} cannot be found.");
        return string.Empty;
    }
}
