namespace CSharpV.Analyzers.Test;

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

internal sealed class DictionaryOptions(IReadOnlyDictionary<string, string> valueTable) : AnalyzerConfigOptions
{
    public override bool TryGetValue(string key, [NotNullWhen(true)] out string? value)
        => valueTable.TryGetValue(key, out value);
}
