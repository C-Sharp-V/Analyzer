namespace CSharpV.CodeFixes;

using System.Collections.Immutable;
using System.Composition;
using System.Threading.Tasks;
using CSharpV.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;

/// <summary>
/// Converts an obsolete <c>&lt;exception&gt;</c> tag to a <c>&lt;precondition&gt;</c> tag with an empty condition (CSV1000).
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ObsoleteExceptionTagCodeFixProvider))]
[Shared]
public sealed class ObsoleteExceptionTagCodeFixProvider : CodeFixProvider
{
    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [Descriptors.ObsoleteExceptionTag.Id];

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc/>
    public override Task RegisterCodeFixesAsync(CodeFixContext context)
        => Task.CompletedTask;
}
