namespace CSharpV.Analyzers;

using System.Collections.Generic;
using Microsoft.CodeAnalysis;

/// <summary>
/// Provides the semantic models of the syntax trees of a compilation, starting from the model of the analyzed tree.
/// </summary>
/// <param name="model">The semantic model of the analyzed syntax tree.</param>
internal sealed class SemanticModelProvider(SemanticModel model)
{
    private readonly Dictionary<SyntaxTree, SemanticModel> ModelTable = new() { [model.SyntaxTree] = model };

    /// <summary>
    /// Gets the compilation.
    /// </summary>
    public Compilation Compilation => model.Compilation;

    /// <summary>
    /// Gets the semantic model of a syntax tree.
    /// </summary>
    /// <param name="tree">The syntax tree.</param>
    /// <returns>The semantic model.</returns>
    public SemanticModel GetModel(SyntaxTree tree)
    {
        if (!ModelTable.TryGetValue(tree, out SemanticModel? Model))
        {
            Model = GetSemanticModel(model.Compilation, tree);
            ModelTable.Add(tree, Model);
        }

        return Model;
    }

#pragma warning disable RS1030 // Do not invoke Compilation.GetSemanticModel() method within a diagnostic analyzer: the code of a method can be spread over several syntax trees, such as the field initializers of a partial type or a private method in another file.
    private static SemanticModel GetSemanticModel(Compilation compilation, SyntaxTree tree)
        => compilation.GetSemanticModel(tree);
#pragma warning restore RS1030
}
