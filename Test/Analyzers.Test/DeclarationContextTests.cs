extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using NUnit.Framework;
using DeclarationContext = Analyzers::CSharpV.Analyzers.DeclarationContext;

// Roslyn runs no syntax node action on the definition of a partial constructor, so these tests call the analysis directly, as a version of Roslyn that runs it would.
[TestFixture]
internal sealed class DeclarationContextTests
{
    private const string Source = """
        public partial class Reader
        {
            public partial Reader(int count);

            public partial Reader(int count)
            {
            }
        }
        """;

    [Test]
    public void TestIgnoresDefinitionOfPartialConstructor()
    {
        SemanticModel Model = CreateModel(out ConstructorDeclarationSyntax Definition, out _);

        List<SyntaxNode> AnalyzedList = Analyze(Model, Definition);

        Assert.That(AnalyzedList, Is.Empty);
    }

    [Test]
    public void TestAnalyzesDefinitionWithImplementation()
    {
        SemanticModel Model = CreateModel(out ConstructorDeclarationSyntax Definition, out ConstructorDeclarationSyntax Implementation);

        List<SyntaxNode> AnalyzedList = Analyze(Model, Implementation);

        Assert.That(AnalyzedList, Is.EqualTo(new SyntaxNode[] { Definition, Implementation }));
    }

    private static SemanticModel CreateModel(out ConstructorDeclarationSyntax definition, out ConstructorDeclarationSyntax implementation)
    {
        SyntaxTree Tree = CSharpSyntaxTree.ParseText(Source, new CSharpParseOptions(LanguageVersion.Preview));
        CSharpCompilation Compilation = CSharpCompilation.Create(
            "Sample",
            [Tree],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        ConstructorDeclarationSyntax[] ConstructorList = [.. Tree.GetRoot().DescendantNodes().OfType<ConstructorDeclarationSyntax>()];

        definition = ConstructorList[0];
        implementation = ConstructorList[1];
        return Compilation.GetSemanticModel(Tree);
    }

#pragma warning disable CS0618 // Type or member is obsolete: Roslyn runs no syntax node action on the definition of a partial constructor, so the context is created directly.
    private static List<SyntaxNode> Analyze(SemanticModel model, SyntaxNode node)
    {
        List<SyntaxNode> AnalyzedList = [];
        SyntaxNodeAnalysisContext Context = new(
            node,
            containingSymbol: null,
            model,
            new AnalyzerOptions([]),
            reportDiagnostic: _ => { },
            isSupportedDiagnostic: _ => true,
            CancellationToken.None);

        DeclarationContext.Analyze(Context, declaration => AnalyzedList.Add(declaration.Node));

        return AnalyzedList;
    }
#pragma warning restore CS0618 // Type or member is obsolete
}
