extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;
using SemanticModelProvider = Analyzers::CSharpV.Analyzers.SemanticModelProvider;

[TestFixture]
internal sealed class SemanticModelProviderTests
{
    [Test]
    public void TestReturnsModelOfAnalyzedTree()
    {
        Compilation Compilation = CreateCompilation(out SyntaxTree Analyzed, out _);
        SemanticModel Model = Compilation.GetSemanticModel(Analyzed);
        SemanticModelProvider Provider = new(Model);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Provider.GetModel(Analyzed), Is.SameAs(Model));
        Assert.That(Provider.Compilation, Is.SameAs(Compilation));
    }

    // Compilation.GetSemanticModel creates a new model on each call, so the same instance shows that the model is kept.
    [Test]
    public void TestKeepsModelOfOtherTree()
    {
        Compilation Compilation = CreateCompilation(out SyntaxTree Analyzed, out SyntaxTree Other);
        SemanticModelProvider Provider = new(Compilation.GetSemanticModel(Analyzed));

        SemanticModel First = Provider.GetModel(Other);
        SemanticModel Second = Provider.GetModel(Other);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(First.SyntaxTree, Is.SameAs(Other));
        Assert.That(Second, Is.SameAs(First));
    }

    private static CSharpCompilation CreateCompilation(out SyntaxTree analyzed, out SyntaxTree other)
    {
        analyzed = CSharpSyntaxTree.ParseText("class First { }");
        other = CSharpSyntaxTree.ParseText("class Second { }");

        return CSharpCompilation.Create("Sample", [analyzed, other]);
    }
}
