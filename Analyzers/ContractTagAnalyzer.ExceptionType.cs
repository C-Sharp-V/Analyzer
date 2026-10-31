namespace CSharpV.Analyzers;

using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Reports exception types of preconditions that cannot be resolved or are invalid (CSV2002 and CSV2003).
/// </summary>
public sealed partial class ContractTagAnalyzer
{
    private static void AnalyzeExceptionType(SemanticModelAnalysisContext context, MethodDeclarationSyntax method, ContractTag tag)
    {
        if (tag.FindAttribute(ContractTag.ExceptionAttributeName) is not XmlTextAttributeSyntax Attribute ||
            context.SemanticModel.GetDeclaredSymbol(method, context.CancellationToken) is not IMethodSymbol MethodSymbol)
        {
            return;
        }

        string TypeName = ContractTag.GetValue(Attribute);
        Location Location = Attribute.GetLocation();

        if (!TryResolveType(context.SemanticModel, method, TypeName, out INamedTypeSymbol? Type))
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.UnresolvedExceptionType, Location, TypeName));
        else if (!DerivesFromArgumentException(context.SemanticModel.Compilation, Type))
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.InvalidExceptionType, Location, TypeName, LocalizedText.Create(nameof(Resources.ExceptionTypeNotArgumentException))));
        else if (!AccessibilityHelper.IsAtLeastAsAccessible(Type, MethodSymbol))
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.InvalidExceptionType, Location, TypeName, LocalizedText.Create(nameof(Resources.ExceptionTypeLessAccessible), MethodSymbol.Name)));
    }

    private static bool TryResolveType(SemanticModel model, MethodDeclarationSyntax method, string typeName, [NotNullWhen(true)] out INamedTypeSymbol? type)
    {
        type = null;

        // As in a cref attribute, type arguments can be written with braces, which cannot appear in a type name otherwise.
        string Name = typeName.Replace('{', '<').Replace('}', '>');
        TypeSyntax TypeSyntax = SyntaxFactory.ParseTypeName(Name, options: method.SyntaxTree.Options, consumeFullText: true);

        if (TypeSyntax.ContainsDiagnostics)
            return false;

        // At the position of the parameter list, the type parameters of the method are visible, as they are in a cref attribute.
        SymbolInfo Info = model.GetSpeculativeSymbolInfo(method.ParameterList.SpanStart, TypeSyntax, SpeculativeBindingOption.BindAsTypeOrNamespace);

        if (Info.Symbol is not INamedTypeSymbol { TypeKind: not TypeKind.Error } NamedType)
            return false;

        type = NamedType;
        return true;
    }

    // When the compilation doesn't know ArgumentException, the type cannot be checked and is not reported.
    private static bool DerivesFromArgumentException(Compilation compilation, INamedTypeSymbol type)
        => !ArgumentExceptionHelper.TryGetType(compilation, out INamedTypeSymbol? ArgumentException) ||
           TypeHelper.IsOrDerivesFrom(type, ArgumentException);
}
