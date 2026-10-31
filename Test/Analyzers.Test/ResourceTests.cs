extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Resources;
using System.Text.RegularExpressions;
using CSharpV.CodeFixes;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed partial class ResourceTests
{
    private const string FrenchCultureName = "fr";

    [TestCase("CSharpV.Analyzers.Resources", typeof(ContractTagAnalyzer))]
    [TestCase("CSharpV.CodeFixes.Resources", typeof(ObsoleteExceptionTagCodeFixProvider))]
    public void TestEveryResourceIsTranslated(string baseName, Type assemblyType)
    {
        ArgumentNullException.ThrowIfNull(assemblyType);

        ResourceManager Manager = new(baseName, assemblyType.Assembly);
        SortedDictionary<string, string> DefaultTable = GetResourceTable(Manager, CultureInfo.InvariantCulture);
        SortedDictionary<string, string> FrenchTable = GetResourceTable(Manager, new CultureInfo(FrenchCultureName));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(DefaultTable, Is.Not.Empty);
        Assert.That(FrenchTable.Keys, Is.EqualTo(DefaultTable.Keys));
    }

    [TestCase("CSharpV.Analyzers.Resources", typeof(ContractTagAnalyzer))]
    [TestCase("CSharpV.CodeFixes.Resources", typeof(ObsoleteExceptionTagCodeFixProvider))]
    public void TestTranslationsKeepFormatItems(string baseName, Type assemblyType)
    {
        ArgumentNullException.ThrowIfNull(assemblyType);

        ResourceManager Manager = new(baseName, assemblyType.Assembly);
        SortedDictionary<string, string> DefaultTable = GetResourceTable(Manager, CultureInfo.InvariantCulture);
        SortedDictionary<string, string> FrenchTable = GetResourceTable(Manager, new CultureInfo(FrenchCultureName));

        using IDisposable Scope = Assert.EnterMultipleScope();

        foreach (KeyValuePair<string, string> Entry in DefaultTable)
            if (FrenchTable.TryGetValue(Entry.Key, out string? FrenchValue))
                Assert.That(GetFormatItems(FrenchValue), Is.EqualTo(GetFormatItems(Entry.Value)), Entry.Key);
    }

    private static SortedDictionary<string, string> GetResourceTable(ResourceManager manager, CultureInfo culture)
    {
        SortedDictionary<string, string> ResourceTable = new(StringComparer.Ordinal);

        if (manager.GetResourceSet(culture, createIfNotExists: true, tryParents: false) is ResourceSet Set)
            foreach (DictionaryEntry Entry in Set)
                if (Entry.Key is string Key && Entry.Value is string Value)
                    ResourceTable.Add(Key, Value);

        return ResourceTable;
    }

    private static List<string> GetFormatItems(string text)
        => [.. FormatItemRegex().Matches(text).Select(p => p.Value).Order(StringComparer.Ordinal)];

    [GeneratedRegex(@"\{\d+\}", RegexOptions.CultureInvariant)]
    private static partial Regex FormatItemRegex();
}
