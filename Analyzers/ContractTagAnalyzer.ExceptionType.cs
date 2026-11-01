namespace CSharpV.Analyzers;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Reports exception types of preconditions that are not types or are invalid (CSV2002 and CSV2003).
/// </summary>
public sealed partial class ContractTagAnalyzer
{
    private static void AnalyzeExceptionType(SemanticModelAnalysisContext context, MethodDeclarationSyntax method, ContractTag tag)
    {
        if (tag.FindAttribute(ContractTag.CrefAttributeName) is not XmlCrefAttributeSyntax Attribute ||
            context.SemanticModel.GetDeclaredSymbol(method, context.CancellationToken) is not IMethodSymbol MethodSymbol)
        {
            return;
        }

        // A cref that is malformed (CS1584) or cannot be resolved (CS1574) is reported by the compiler, and is not reported again.
        if (Attribute.ContainsDiagnostics ||
            context.SemanticModel.GetSymbolInfo(Attribute.Cref, context.CancellationToken).Symbol is not ISymbol Symbol)
        {
            return;
        }

        string TypeName = Attribute.Cref.ToString();
        Location Location = Attribute.GetLocation();

        if (Symbol is not INamedTypeSymbol Type)
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.ExceptionIsNotType, Location, TypeName));
        else if (!DerivesFromArgumentException(context.SemanticModel.Compilation, Type))
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.InvalidExceptionType, Location, TypeName, LocalizedText.Create(nameof(Resources.ExceptionTypeNotArgumentException))));
        else if (!AccessibilityHelper.IsAtLeastAsAccessible(Type, MethodSymbol))
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.InvalidExceptionType, Location, TypeName, LocalizedText.Create(nameof(Resources.ExceptionTypeLessAccessible), MethodSymbol.Name)));
    }

    // When the compilation doesn't know ArgumentException, the type cannot be checked and is not reported.
    private static bool DerivesFromArgumentException(Compilation compilation, INamedTypeSymbol type)
        => !ArgumentExceptionHelper.TryGetType(compilation, out INamedTypeSymbol? ArgumentException) ||
           TypeHelper.IsOrDerivesFrom(type, ArgumentException);
}
