namespace CSharpV.Analyzers;

using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Reports exception types of preconditions that are not types or are invalid (CSV2002 and CSV2003).
/// </summary>
public sealed partial class ContractTagAnalyzer
{
    private static void AnalyzeExceptionType(SemanticModelAnalysisContext context, ContractTag tag, ImmutableArray<CodeMember> coveredList)
    {
        // A cref that is malformed (CS1584) or cannot be resolved (CS1574) is reported by the compiler, and is not reported again.
        if (tag.FindAttribute(ContractTag.CrefAttributeName) is not XmlCrefAttributeSyntax Attribute ||
            Attribute.ContainsDiagnostics ||
            context.SemanticModel.GetSymbolInfo(Attribute.Cref, context.CancellationToken).Symbol is not ISymbol Symbol)
        {
            return;
        }

        string TypeName = Attribute.Cref.ToString();
        Location Location = Attribute.GetLocation();

        if (Symbol is not INamedTypeSymbol Type)
        {
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.ExceptionIsNotType, Location, TypeName));
            return;
        }

        // A tag whose accessor attribute selects no accessor applies to no code member, and its type is not checked.
        if (coveredList.Length == 0)
            return;

        if (!DerivesFromArgumentException(context.SemanticModel.Compilation, Type))
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.InvalidExceptionType, Location, TypeName, LocalizedText.Create(nameof(Resources.ExceptionTypeNotArgumentException))));
        else if (coveredList.FirstOrDefault(member => !AccessibilityHelper.IsAtLeastAsAccessible(Type, member.Symbol)) is CodeMember LessAccessible)
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.InvalidExceptionType, Location, TypeName, new LocalizedFormat(nameof(Resources.ExceptionTypeLessAccessible), LessAccessible.LowercaseKind, LessAccessible.Name)));
    }

    // When the compilation doesn't know ArgumentException, the type cannot be checked and is not reported.
    private static bool DerivesFromArgumentException(Compilation compilation, INamedTypeSymbol type)
        => !ArgumentExceptionHelper.TryGetType(compilation, out INamedTypeSymbol? ArgumentException) ||
           TypeHelper.IsOrDerivesFrom(type, ArgumentException);
}
