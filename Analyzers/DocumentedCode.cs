namespace CSharpV.Analyzers;

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Represents the code that a documentation comment documents: a method, a constructor, a primary constructor, an accessor, or nothing for a type without a primary constructor.
/// </summary>
/// <param name="Kind">The kind of code, as it begins a diagnostic message in the language of the message, such as <c>Method</c>.</param>
/// <param name="Name">The name of the method, of the type for a constructor or a type, or of the property or the indexer for an accessor.</param>
/// <param name="IsConstructor">Whether the code is the code of a constructor.</param>
/// <param name="Roots">The syntax nodes that contain the code, such as the declaration of a method or the initializers of fields.</param>
/// <param name="ImplicitBaseConstructor">The base constructor that the code calls implicitly, if any.</param>
[DebuggerDisplay("{Kind,nq} {Name,nq}")]
internal sealed record DocumentedCode(LocalizableString Kind, string Name, bool IsConstructor, ImmutableArray<SyntaxNode> Roots, IMethodSymbol? ImplicitBaseConstructor)
{
    /// <summary>
    /// Gets the documented code of a declaration.
    /// </summary>
    /// <param name="declaration">The declaration of a method, a constructor or a type.</param>
    /// <param name="model">The semantic model of the declaration.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The documented code, or <see langword="null"/> if the declaration is not in scope, such as a static constructor or a method without a body.</returns>
    public static DocumentedCode? Create(SyntaxNode declaration, SemanticModel model, CancellationToken cancellationToken)
    {
        DocumentedCode? Result = null;

        if (declaration is MethodDeclarationSyntax Method)
            Result = CreateForMethod(Method, model, cancellationToken);
        else if (declaration is ConstructorDeclarationSyntax Constructor)
            Result = CreateForConstructor(Constructor, model, cancellationToken);
        else if (declaration is BaseTypeDeclarationSyntax)
            Result = CreateForType((MemberDeclarationSyntax)declaration, model, cancellationToken);
        else if (declaration is DelegateDeclarationSyntax)
            Result = CreateForType((MemberDeclarationSyntax)declaration, model, cancellationToken);

        return Result;
    }

    /// <summary>
    /// Gets the documented code of an accessor of a property or an indexer.
    /// </summary>
    /// <param name="accessor">The accessor.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The documented code, with no syntax node if the accessor is auto-implemented.</returns>
    public static DocumentedCode CreateForAccessor(CodeMember accessor, CancellationToken cancellationToken)
    {
        // The documentation of a partial property is on its definition, and the code in its implementation.
        IMethodSymbol CodeSymbol = accessor.Symbol.PartialImplementationPart ?? accessor.Symbol;

        // The code of an accessor is its body or expression body: the initializer of a property runs in the constructors.
        List<SyntaxNode> RootList = [.. CodeSymbol.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax(cancellationToken)).Where(HasAccessorCode)];

        return new DocumentedCode(accessor.CapitalizedKind, accessor.Name, IsConstructor: false, [.. RootList], ImplicitBaseConstructor: null);
    }

    private static bool HasAccessorCode(SyntaxNode declaration)
        => declaration is ArrowExpressionClauseSyntax or AccessorDeclarationSyntax { Body: not null } or AccessorDeclarationSyntax { ExpressionBody: not null };

    private static DocumentedCode? CreateForMethod(MethodDeclarationSyntax method, SemanticModel model, CancellationToken cancellationToken)
    {
        SyntaxNode? CodeDeclaration = method.Body is not null || method.ExpressionBody is not null
            ? method
            : GetPartialImplementation(method, model, cancellationToken);

        return CodeDeclaration is null
            ? null
            : new DocumentedCode(LocalizedText.Create(nameof(Resources.CodeKindMethod)), method.Identifier.ValueText, IsConstructor: false, [CodeDeclaration], ImplicitBaseConstructor: null);
    }

    // The documentation of a partial method is on its definition, and the code in its implementation.
    private static MethodDeclarationSyntax? GetPartialImplementation(MethodDeclarationSyntax method, SemanticModel model, CancellationToken cancellationToken)
    {
        // ! The declared symbol is never null for a method declaration.
        IMethodSymbol DeclaredSymbol = model.GetDeclaredSymbol(method, cancellationToken)!;

#pragma warning disable IDE0046 // Convert to conditional expression
        if (DeclaredSymbol.PartialImplementationPart is IMethodSymbol Implementation)
        {
            SyntaxReference DeclaringSyntaxReference = Implementation.DeclaringSyntaxReferences.First();
            return DeclaringSyntaxReference.GetSyntax(cancellationToken) as MethodDeclarationSyntax;
        }
        else
        {
            return null;
        }
#pragma warning restore IDE0046 // Convert to conditional expression
    }

    private static DocumentedCode? CreateForConstructor(ConstructorDeclarationSyntax constructor, SemanticModel model, CancellationToken cancellationToken)
    {
        if (constructor.Modifiers.Any(SyntaxKind.StaticKeyword) ||
            model.GetDeclaredSymbol(constructor, cancellationToken) is not IMethodSymbol Symbol)
        {
            return null;
        }

        // The documentation of a partial constructor is on its definition, and the code, with the constructor initializer, in its implementation.
        ConstructorDeclarationSyntax CodeDeclaration = Symbol.PartialImplementationPart?.DeclaringSyntaxReferences[0].GetSyntax(cancellationToken) as ConstructorDeclarationSyntax ?? constructor;
        List<SyntaxNode> RootList = [CodeDeclaration];

        // Field initializers run in every constructor that doesn't chain to another one of the same type.
        if (CodeDeclaration.Initializer is null || CodeDeclaration.Initializer.IsKind(SyntaxKind.BaseConstructorInitializer))
            RootList.AddRange(GetInstanceInitializers(Symbol.ContainingType, cancellationToken));

        // A constructor without an initializer calls the base constructor implicitly, and this call, to the constructor that the compiler chose, is in the code of the constructor.
        return new DocumentedCode(LocalizedText.Create(nameof(Resources.CodeKindConstructor)), constructor.Identifier.ValueText, IsConstructor: true, [.. RootList], ImplicitBaseConstructor: null);
    }

    private static DocumentedCode? CreateForType(MemberDeclarationSyntax declaration, SemanticModel model, CancellationToken cancellationToken)
    {
        // ! The declared symbol is never null for a member declaration.
        INamedTypeSymbol Type = (INamedTypeSymbol)model.GetDeclaredSymbol(declaration, cancellationToken)!;

        List<TypeDeclarationSyntax> PrimaryDeclarationList = GetPrimaryConstructorDeclarations(Type, cancellationToken);

        if (PrimaryDeclarationList.Count == 0)
            return new DocumentedCode(GetTypeKind(declaration), Type.Name, IsConstructor: false, [], ImplicitBaseConstructor: null);

        List<SyntaxNode> RootList = [];
        IMethodSymbol? ImplicitBaseConstructor = null;

        if (PrimaryDeclarationList.SelectMany(primary => primary.BaseList?.Types ?? default).OfType<PrimaryConstructorBaseTypeSyntax>().FirstOrDefault() is PrimaryConstructorBaseTypeSyntax BaseCall)
            RootList.Add(BaseCall);
        else
            ImplicitBaseConstructor = GetImplicitBaseConstructor(Type);

        RootList.AddRange(GetInstanceInitializers(Type, cancellationToken));

        return new DocumentedCode(LocalizedText.Create(nameof(Resources.CodeKindConstructor)), Type.Name, IsConstructor: true, [.. RootList], ImplicitBaseConstructor);
    }

    private static List<TypeDeclarationSyntax> GetPrimaryConstructorDeclarations(INamedTypeSymbol type, CancellationToken cancellationToken)
        => [
            .. type.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax(cancellationToken))
                                             .OfType<TypeDeclarationSyntax>()
                                             .Where(declaration => declaration.ParameterList is not null),
        ];

    private static LocalizableResourceString GetTypeKind(MemberDeclarationSyntax declaration) => declaration switch
    {
        RecordDeclarationSyntax Record => LocalizedText.Create(Record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) ? nameof(Resources.CodeKindRecordStruct) : nameof(Resources.CodeKindRecord)),
        StructDeclarationSyntax => LocalizedText.Create(nameof(Resources.CodeKindStruct)),
        InterfaceDeclarationSyntax => LocalizedText.Create(nameof(Resources.CodeKindInterface)),
        EnumDeclarationSyntax => LocalizedText.Create(nameof(Resources.CodeKindEnum)),
        DelegateDeclarationSyntax => LocalizedText.Create(nameof(Resources.CodeKindDelegate)),
        _ => LocalizedText.Create(nameof(Resources.CodeKindClass)),
    };

    private static IEnumerable<SyntaxNode> GetInstanceInitializers(INamedTypeSymbol type, CancellationToken cancellationToken)
    {
        foreach (SyntaxReference Reference in type.DeclaringSyntaxReferences)
        {
            if (Reference.GetSyntax(cancellationToken) is not TypeDeclarationSyntax Declaration)
                continue;

            foreach (MemberDeclarationSyntax Member in Declaration.Members)
            {
                if (Member.Modifiers.Any(SyntaxKind.StaticKeyword) || Member.Modifiers.Any(SyntaxKind.ConstKeyword))
                    continue;

                if (Member is FieldDeclarationSyntax Field)
                {
                    foreach (VariableDeclaratorSyntax Variable in Field.Declaration.Variables)
                        if (Variable.Initializer is not null)
                            yield return Variable.Initializer;
                }
                else if (Member is PropertyDeclarationSyntax { Initializer: not null } Property)
                {
                    yield return Property.Initializer;
                }
            }
        }
    }

    // A primary constructor without a base call has no code for the call to the base constructor. Overload resolution without arguments prefers a constructor without parameters, then one whose parameters are all optional, then one with a params parameter.
    private static IMethodSymbol? GetImplicitBaseConstructor(INamedTypeSymbol type)
    {
        if (type.TypeKind != TypeKind.Class || type.BaseType is not INamedTypeSymbol BaseType || BaseType.SpecialType == SpecialType.System_Object)
            return null;

        List<IMethodSymbol> CandidateList = [.. BaseType.InstanceConstructors.Where(constructor => constructor.Parameters.All(parameter => parameter.IsOptional || parameter.IsParams))];

        return CandidateList.FirstOrDefault(constructor => constructor.Parameters.Length == 0) ??
               CandidateList.FirstOrDefault(constructor => constructor.Parameters.All(parameter => parameter.IsOptional)) ??
               CandidateList.FirstOrDefault();
    }
}
