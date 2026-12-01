namespace CSharpV.Analyzers.Test;

using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

// An additional file that doesn't exist, such as the trigger file before the first verification.
internal sealed class TestAdditionalText(string path) : AdditionalText
{
    public override string Path { get; } = path;

    public override SourceText? GetText(CancellationToken cancellationToken = default) => null;
}
