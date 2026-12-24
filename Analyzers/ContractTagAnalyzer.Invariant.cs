namespace CSharpV.Analyzers;

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using CSharpV.StrykerTools;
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

        // Stryker disable once Statement : without invariant tags, the loops below report nothing, so the return only saves that work.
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
    {
        if (type is ClassDeclarationSyntax or StructDeclarationSyntax or RecordDeclarationSyntax)
        {
            // ! When this method is reached, type always has a declared symbol.
            INamedTypeSymbol Symbol = model.GetDeclaredSymbol(type, cancellationToken)!;
            if (!Symbol.IsStatic)
                return true;
        }

        return false;
    }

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
        // ! A well-formed tag has a condition attribute, which the compiler parses as a text attribute, since its name is neither cref nor name.
        XmlTextAttributeSyntax Attribute = (XmlTextAttributeSyntax)tag.FindAttribute(ContractTag.ConditionAttributeName)!;

        string Text = ContractTag.GetValue(Attribute);
        ExpressionSyntax Expression = SyntaxFactory.ParseExpression(Text, options: Attribute.SyntaxTree.Options, consumeFullText: true);

        if (UsesUnknownOperator(Expression, isPostcondition: false))
            return;

        if (HasSyntaxError(Expression))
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
        // Stryker disable once Boolean : the errors ignored in a postcondition are about out parameters and the structure a constructor creates, which an invariant method does not have.
        if (HasBindingError(boundModel, expression, isPostcondition: false, context.CancellationToken) ||
            expression.DescendantNodesAndSelf().Any(node => HasSideEffect(node) || node is BaseExpressionSyntax))
        {
            ReportInvalidInvariant(context, invariant.Attribute, invariant.Text);
            return;
        }

        IOperation Operation = GetConditionOperation(boundModel, expression, context.CancellationToken);

        // ! The condition is bound in a synthetic method, which always has a containing type.
        INamedTypeSymbol Type = boundModel.GetEnclosingSymbol(expression.SpanStart, context.CancellationToken)!.ContainingType;
        InvariantScope Scope = new(Type, new SemanticModelProvider(boundModel), context.CancellationToken);

        if (TryFindMutableMember(Operation, Scope, out LocalizableString Kind, out string Name))
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.InvariantReadsMutableState, invariant.Attribute.GetLocation(), invariant.Text, Kind, Name));
    }

    // An invariant reads only state that doesn't change after construction, or that only its assembly can write, where the verification checks each member that writes it.
    private static bool TryFindMutableMember(IOperation operation, InvariantScope scope, out LocalizableString kind, out string name)
    {
        foreach (IOperation Item in GetEvaluatedOperations(operation).OrderBy(item => item.Syntax.SpanStart))
            if (IsMutableMemberReference(Item, scope, out kind, out name) || IsMutableImplicitRead(Item, scope, out kind, out name))
                return true;

        kind = MemberKind(nameof(Resources.MemberKindMember));
        name = string.None;
        return false;
    }

    private static bool IsMutableMemberReference(IOperation operation, InvariantScope scope, out LocalizableString kind, out string name)
    {
        switch (operation)
        {
            case IFieldReferenceOperation { Field: IFieldSymbol Field } Reference when IsReadThroughThisOrStatic(Field, Reference.Instance):
                (kind, name) = (MemberKind(nameof(Resources.MemberKindField)), Field.Name);
                return !IsAllowedField(Field, scope);

            case IPropertyReferenceOperation { Property: IPropertySymbol Property } Reference when IsReadThroughThisOrStatic(Property, Reference.Instance):
                (kind, name) = Property.IsIndexer
                    ? (MemberKind(nameof(Resources.MemberKindIndexer)), SyntaxFacts.GetText(SyntaxKind.ThisKeyword))
                    : (MemberKind(nameof(Resources.MemberKindProperty)), Property.Name);
                return Property.IsIndexer || !IsAllowedProperty(Property, scope);

            case IInvocationOperation { TargetMethod: IMethodSymbol { IsStatic: false } Method } Invocation when IsThis(Invocation.Instance):
                (kind, name) = (MemberKind(nameof(Resources.MemberKindMethod)), Method.Name);
                return !HasAllowedBody(Method, scope);

            case IMethodReferenceOperation { Method: IMethodSymbol { IsStatic: false } Method } Reference when IsThis(Reference.Instance):
                (kind, name) = (MemberKind(nameof(Resources.MemberKindMethod)), Method.Name);
                return !HasAllowedBody(Method, scope);

            case IEventReferenceOperation { Event: IEventSymbol Event } Reference when IsReadThroughThisOrStatic(Event, Reference.Instance):
                (kind, name) = (MemberKind(nameof(Resources.MemberKindEvent)), Event.Name);
                return true;

            // The synthetic method where the condition is bound has no parameter: a parameter of a method is that of a primary constructor, which C# allows to be assigned, unless it is the parameter of a lambda.
            case IParameterReferenceOperation Reference when Reference.Parameter.ContainingSymbol is IMethodSymbol { MethodKind: MethodKind.Constructor }:
                (kind, name) = (MemberKind(nameof(Resources.MemberKindParameter)), Reference.Parameter.Name);
                return true;

            default:
                (kind, name) = (MemberKind(nameof(Resources.MemberKindMember)), string.None);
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

        return Value is IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance } ||
               (Value is IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.PatternInput } && IsMatchedWithThis(GetEnclosingPattern(Value)));
    }

    // A property cannot change after construction if it has no set accessor, if its get accessor has no body, and if it cannot be overridden: a get-only auto-property, an auto-property with an init accessor, or a positional property of a record.
    private static bool IsImmutableProperty(IPropertySymbol property, InvariantScope scope)
    {
        if (property.SetMethod is IMethodSymbol { IsInitOnly: false } || property.GetMethod is null || CanBeOverridden(property, scope.Type.IsSealed))
            return false;

        // The definition of a partial property has no body, and its implementation always has one.
        IPropertySymbol CodeProperty = property.PartialImplementationPart ?? property;
        List<SyntaxNode> DeclarationList = [.. CodeProperty.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax(scope.CancellationToken))];

        // A property of a referenced assembly has no source, and its get accessor may have a body.
        return DeclarationList is [SyntaxNode Declaration] && HasGetAccessorWithoutBody(Declaration);
    }

    // The members of an interface are implemented by other types, even when the type that has the invariant is sealed.
    private static bool CanBeOverridden(ISymbol member, bool isSealed)
        => member.ContainingType.TypeKind == TypeKind.Interface ||
           ((member.IsAbstract || member.IsVirtual || member.IsOverride) && !member.IsSealed && !isSealed);

    // ! The parser gives an accessor list to every property declaration without an expression body.
    private static bool HasGetAccessorWithoutBody(SyntaxNode declaration) => declaration switch
    {
        ParameterSyntax => true,
        PropertyDeclarationSyntax { ExpressionBody: null } Property =>
            Property.AccessorList!.Accessors.Any(accessor => accessor.IsKind(SyntaxKind.GetAccessorDeclaration) && accessor.Body is null && accessor.ExpressionBody is null),
        _ => false,
    };
}
