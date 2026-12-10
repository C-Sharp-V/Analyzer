namespace CSharpV.Analyzers;

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

/// <content>
/// Reports problems in <c>&lt;invariant&gt;</c> tags (CSV2012 to CSV2015).
/// </content>
public sealed partial class ContractTagAnalyzer
{
    private static void AnalyzeInvariants(SemanticModelAnalysisContext context, MemberDeclarationSyntax member, bool isCSharpV, List<InvariantCondition> invariantList)
    {
        List<ContractTag> TagList = [.. DocumentationTag.GetTags(member).Where(tag => tag.LocalName == ContractTag.InvariantName).Select(tag => new ContractTag(tag))];

        if (TagList.Count == 0)
            return;

        if (member is not TypeDeclarationSyntax Type || !IsInvariantSupported(context.SemanticModel, Type, context.CancellationToken))
        {
            foreach (ContractTag Tag in TagList)
                ReportInvariantNotSupported(context, member, Tag);

            return;
        }

        foreach (ContractTag Tag in TagList)
        {
            AnalyzeDescription(context, Tag);

            if (!IsMalformed(context, Tag) && isCSharpV)
                AddInvariant(context, Type, Tag, invariantList);
        }
    }

    // An invariant states a property of the instances of a class that is not static, or of a structure, records included.
    private static bool IsInvariantSupported(SemanticModel model, TypeDeclarationSyntax type, CancellationToken cancellationToken)
        => type is ClassDeclarationSyntax or StructDeclarationSyntax or RecordDeclarationSyntax &&
           model.GetDeclaredSymbol(type, cancellationToken) is INamedTypeSymbol { IsStatic: false };

    private static void ReportInvariantNotSupported(SemanticModelAnalysisContext context, MemberDeclarationSyntax member, ContractTag tag)
    {
        LocalizableString Kind;
        string Name;

        if (member is ClassDeclarationSyntax Class)
            (Kind, Name) = (MemberKind(nameof(Resources.MemberKindStaticClass)), Class.Identifier.ValueText);
        else
            GetKindAndName(context.SemanticModel, member, out Kind, out Name);

        context.ReportDiagnostic(Diagnostic.Create(Descriptors.InvariantNotSupported, tag.Name.GetLocation(), Kind, Name));
    }

    private static void AddInvariant(SemanticModelAnalysisContext context, TypeDeclarationSyntax type, ContractTag tag, List<InvariantCondition> invariantList)
    {
        // A well-formed tag has a condition attribute, which the compiler parses as a text attribute, since its name is neither cref nor name.
        if (tag.FindAttribute(ContractTag.ConditionAttributeName) is not XmlTextAttributeSyntax Attribute)
            return;

        string Text = ContractTag.GetValue(Attribute);
        ExpressionSyntax Expression = SyntaxFactory.ParseExpression(Text, options: Attribute.SyntaxTree.Options, consumeFullText: true);

        if (Expression.GetDiagnostics().Any(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error))
        {
            ReportInvalidInvariant(context, Attribute, Text);
            return;
        }

        invariantList.Add(new InvariantCondition(type, Attribute, Text, Expression));
    }

    private static void ReportInvalidInvariant(SemanticModelAnalysisContext context, XmlTextAttributeSyntax attribute, string text)
        => context.ReportDiagnostic(Diagnostic.Create(Descriptors.InvalidInvariantCondition, attribute.GetLocation(), text));

    private static BlockSyntax CreateInvariantBody(IEnumerable<InvariantCondition> invariants)
    {
        TypeSyntax BoolType = SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.BoolKeyword));

        return SyntaxFactory.Block(invariants.Select(invariant => SyntaxFactory.Block(CreateLocalDeclaration(BoolType, ConditionVariableName, invariant.Expression.WithAdditionalAnnotations(invariant.Annotation)))));
    }

    private static void ValidateInvariant(SemanticModelAnalysisContext context, SemanticModel boundModel, InvariantCondition invariant, ExpressionSyntax expression)
    {
        // Rules 1, 2, 5, 8 and 9 of condition validity apply to an invariant: an invariant is a property of the instances of the type, and can use members of any accessibility.
        if (HasBindingError(boundModel, expression, isPostcondition: false, context.CancellationToken) ||
            expression.DescendantNodesAndSelf().Any(node => HasSideEffect(node) || node is BaseExpressionSyntax))
        {
            ReportInvalidInvariant(context, invariant.Attribute, invariant.Text);
            return;
        }

        IOperation Operation = GetConditionOperation(boundModel, expression, context.CancellationToken);

        if (TryFindMutableMember(Operation, context.CancellationToken, out LocalizableString Kind, out string Name))
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.InvariantReadsMutableState, invariant.Attribute.GetLocation(), invariant.Text, Kind, Name));
    }

    // In this version, an invariant reads only state that doesn't change after construction, so that it holds at any time.
    private static bool TryFindMutableMember(IOperation operation, CancellationToken cancellationToken, out LocalizableString kind, out string name)
    {
        foreach (IOperation Item in operation.DescendantsAndSelf().OrderBy(item => item.Syntax.SpanStart))
            if (IsMutableMemberReference(Item, cancellationToken, out kind, out name))
                return true;

        kind = MemberKind(nameof(Resources.MemberKindMember));
        name = string.Empty;
        return false;
    }

    private static bool IsMutableMemberReference(IOperation operation, CancellationToken cancellationToken, out LocalizableString kind, out string name)
    {
        switch (operation)
        {
            case IFieldReferenceOperation { Field: IFieldSymbol Field } Reference when IsReadThroughThisOrStatic(Field, Reference.Instance):
                (kind, name) = (MemberKind(nameof(Resources.MemberKindField)), Field.Name);
                return !Field.IsConst && !Field.IsReadOnly;

            case IPropertyReferenceOperation { Property: IPropertySymbol Property } Reference when IsReadThroughThisOrStatic(Property, Reference.Instance):
                (kind, name) = Property.IsIndexer
                    ? (MemberKind(nameof(Resources.MemberKindIndexer)), SyntaxFacts.GetText(SyntaxKind.ThisKeyword))
                    : (MemberKind(nameof(Resources.MemberKindProperty)), Property.Name);
                return Property.IsIndexer || !IsImmutableProperty(Property, cancellationToken);

            case IInvocationOperation { TargetMethod: IMethodSymbol { IsStatic: false } Method } Invocation when IsThis(Invocation.Instance):
                (kind, name) = (MemberKind(nameof(Resources.MemberKindMethod)), Method.Name);
                return true;

            case IEventReferenceOperation { Event: IEventSymbol Event } Reference when IsReadThroughThisOrStatic(Event, Reference.Instance):
                (kind, name) = (MemberKind(nameof(Resources.MemberKindEvent)), Event.Name);
                return true;

            // The synthetic method where the condition is bound has no parameter: a parameter of a method is that of a primary constructor, which C# allows to be assigned, unless it is the parameter of a lambda.
            case IParameterReferenceOperation { Parameter: IParameterSymbol Parameter } when Parameter.ContainingSymbol is IMethodSymbol { MethodKind: MethodKind.Constructor }:
                (kind, name) = (MemberKind(nameof(Resources.MemberKindParameter)), Parameter.Name);
                return true;

            default:
                (kind, name) = (MemberKind(nameof(Resources.MemberKindMember)), string.Empty);
                return false;
        }
    }

    // The members of other values are not examined: whether they read state that can change depends on their type, and the translation to Dafny checks them.
    private static bool IsReadThroughThisOrStatic(ISymbol member, IOperation? instance)
        => member.IsStatic || IsThis(instance);

    private static bool IsThis(IOperation? instance)
    {
        IOperation? Value = instance;

        while (Value is IConversionOperation Conversion)
            Value = Conversion.Operand;

        return Value is IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance };
    }

    // A property cannot change after construction if it has no set accessor, and if its get accessor has no body: a get-only auto-property, an auto-property with an init accessor, or a positional property of a record.
    private static bool IsImmutableProperty(IPropertySymbol property, CancellationToken cancellationToken)
    {
        if (property.SetMethod is IMethodSymbol { IsInitOnly: false } || property.GetMethod is null)
            return false;

        List<SyntaxNode> DeclarationList = [.. property.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax(cancellationToken))];

        // A property of a referenced assembly has no source, and its get accessor may have a body.
        return DeclarationList.Count > 0 && DeclarationList.All(HasGetAccessorWithoutBody);
    }

    private static bool HasGetAccessorWithoutBody(SyntaxNode declaration) => declaration switch
    {
        ParameterSyntax => true,
        PropertyDeclarationSyntax { ExpressionBody: null, AccessorList: AccessorListSyntax AccessorList } =>
            AccessorList.Accessors.Any(accessor => accessor.IsKind(SyntaxKind.GetAccessorDeclaration) && accessor.Body is null && accessor.ExpressionBody is null),
        _ => false,
    };
}
