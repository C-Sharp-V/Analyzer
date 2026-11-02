namespace CSharpV.Analyzers;

using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Reports invalid conditions in contract tags (CSV2004 and CSV2006).
/// </summary>
public sealed partial class ContractTagAnalyzer
{
    private const string ResultKeyword = "result";
    private const string NameOfKeyword = "nameof";
    private const string ReturnValueVariableName = "CSharpV_Result";
    private const string ConditionVariableName = "CSharpV_Condition";
    private const string TaskName = "System.Threading.Tasks.Task";
    private const string ValueTaskName = "System.Threading.Tasks.ValueTask";

    private static void AddCondition(SemanticModelAnalysisContext context, MethodDeclarationSyntax method, ContractTag tag, List<ContractCondition> conditionList)
    {
        // ! If we reach this step, the tag is always a text attribute.
        XmlAttributeSyntax TagAttribute = tag.FindAttribute(ContractTag.ConditionAttributeName)!;
        Debug.Assert(TagAttribute is XmlTextAttributeSyntax, "If we reach this step, the tag is always a text attribute");
        XmlTextAttributeSyntax Attribute = (XmlTextAttributeSyntax)TagAttribute;

        string Text = ContractTag.GetValue(Attribute);
        ExpressionSyntax Expression = SyntaxFactory.ParseExpression(Text, options: method.SyntaxTree.Options, consumeFullText: true);
        ContractCondition Condition = new(method, Attribute, Text, Expression, IsPostcondition: tag.Kind == ContractTagKind.Postcondition);

        if (Expression.GetDiagnostics().Any(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error) ||
            (Condition.IsPostcondition && DeclaresResultVariable(Expression)))
        {
            ReportInvalidCondition(context, Condition);
        }
        else
        {
            conditionList.Add(Condition);
        }
    }

    private static void ReportInvalidCondition(SemanticModelAnalysisContext context, ContractCondition condition)
    {
        DiagnosticDescriptor Descriptor = condition.IsPostcondition ? Descriptors.InvalidPostconditionCondition : Descriptors.InvalidPreconditionCondition;
        context.ReportDiagnostic(Diagnostic.Create(Descriptor, condition.Attribute.GetLocation(), condition.Text));
    }

    private static void ValidateConditions(SemanticModelAnalysisContext context, List<ContractCondition> conditionList)
    {
        if (conditionList.Count == 0)
            return;

        SemanticModel BoundModel = BindConditions(context.SemanticModel, conditionList, context.CancellationToken);
        SyntaxNode BoundRoot = BoundModel.SyntaxTree.GetRoot(context.CancellationToken);

        foreach (ContractCondition Condition in conditionList)
        {
            SyntaxNode Node = BoundRoot.GetAnnotatedNodes(Condition.Annotation).FirstOrDefault();
            Debug.Assert(Node is ExpressionSyntax, "The node is created as an expression syntax");
            ExpressionSyntax BoundExpression = (ExpressionSyntax)Node;

            if (!IsValidCondition(BoundModel, Condition, BoundExpression, context.CancellationToken))
                ReportInvalidCondition(context, Condition);
        }
    }

    private static SemanticModel BindConditions(SemanticModel model, List<ContractCondition> conditionList, CancellationToken cancellationToken)
    {
        Dictionary<MethodDeclarationSyntax, BlockSyntax> BodyTable = [];

        foreach (IGrouping<MethodDeclarationSyntax, ContractCondition> Group in conditionList.GroupBy(condition => condition.Method))
            BodyTable.Add(Group.Key, CreateConditionBody(model, Group.Key, Group, cancellationToken));

        SyntaxTree Tree = model.SyntaxTree;
        SyntaxNode BoundRoot = Tree.GetRoot(cancellationToken).ReplaceNodes(BodyTable.Keys, (original, _) => ReplaceBody(original, BodyTable[original]));
        SyntaxTree BoundTree = Tree.WithRootAndOptions(BoundRoot, Tree.Options);
        Compilation BoundCompilation = model.Compilation.ReplaceSyntaxTree(Tree, BoundTree);

        return GetSemanticModel(BoundCompilation, BoundTree);
    }

#pragma warning disable RS1030 // Do not invoke Compilation.GetSemanticModel() method within a diagnostic analyzer: a speculative semantic model reports no binding error, so the conditions are bound in a copy of the tree with its own semantic model.
    private static SemanticModel GetSemanticModel(Compilation compilation, SyntaxTree tree)
        => compilation.GetSemanticModel(tree);
#pragma warning restore RS1030

    private static MethodDeclarationSyntax ReplaceBody(MethodDeclarationSyntax method, BlockSyntax body)
    {
        // A method without a body is bound as if it had one, so the modifiers that forbid a body are removed.
        SyntaxTokenList ModifierList = SyntaxFactory.TokenList(method.Modifiers.Where(modifier => !modifier.IsKind(SyntaxKind.AbstractKeyword) && !modifier.IsKind(SyntaxKind.ExternKeyword)));

        return method.WithModifiers(ModifierList).WithBody(body).WithExpressionBody(null).WithSemicolonToken(default);
    }

    private static BlockSyntax CreateConditionBody(SemanticModel model, MethodDeclarationSyntax method, IEnumerable<ContractCondition> conditions, CancellationToken cancellationToken)
    {
        // ! The declared symbol is always a method symbol, even if it represents something invalid.
        IMethodSymbol DeclaredSymbol = model.GetDeclaredSymbol(method, cancellationToken)!;
        TypeSyntax? ResultType = GetResultType(model.Compilation, DeclaredSymbol);

        return SyntaxFactory.Block(conditions.Select(condition => CreateConditionBlock(condition, condition.IsPostcondition ? ResultType : null)));
    }

    private static BlockSyntax CreateConditionBlock(ContractCondition condition, TypeSyntax? resultType)
    {
        List<StatementSyntax> StatementList = [];

        if (resultType is not null)
            StatementList.Add(CreateLocalDeclaration(resultType, ReturnValueVariableName, SyntaxFactory.PostfixUnaryExpression(SyntaxKind.SuppressNullableWarningExpression, SyntaxFactory.LiteralExpression(SyntaxKind.DefaultLiteralExpression))));

        // Without a return value, the keyword is still replaced, so that it binds to an undeclared name.
        ExpressionSyntax Expression = condition.IsPostcondition ? ReplaceResultKeyword(condition.Expression) : condition.Expression;

        TypeSyntax BoolType = SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.BoolKeyword));
        StatementList.Add(CreateLocalDeclaration(BoolType, ConditionVariableName, Expression.WithAdditionalAnnotations(condition.Annotation)));

        return SyntaxFactory.Block(StatementList);
    }

    // As with a variable called field in a property accessor, a variable called result must be declared as @result in a postcondition.
    private static bool DeclaresResultVariable(ExpressionSyntax expression)
        => expression.DescendantNodesAndSelf().Any(node => GetDeclaredIdentifier(node).Text == ResultKeyword);

    private static SyntaxToken GetDeclaredIdentifier(SyntaxNode node) => node switch
    {
        ParameterSyntax Parameter => Parameter.Identifier,
        SingleVariableDesignationSyntax Designation => Designation.Identifier,
        FromClauseSyntax From => From.Identifier,
        LetClauseSyntax Let => Let.Identifier,
        JoinClauseSyntax Join => Join.Identifier,
        JoinIntoClauseSyntax JoinInto => JoinInto.Identifier,
        QueryContinuationSyntax Continuation => Continuation.Identifier,
        _ => default,
    };

    private static ExpressionSyntax ReplaceResultKeyword(ExpressionSyntax expression)
    {
        IEnumerable<IdentifierNameSyntax> KeywordList = expression.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Where(IsResultKeyword);

        return expression.ReplaceNodes(KeywordList, (original, _) => CreateReturnValueReference(original));
    }

    private static ExpressionSyntax CreateReturnValueReference(IdentifierNameSyntax keyword)
    {
        IdentifierNameSyntax Reference = SyntaxFactory.IdentifierName(ReturnValueVariableName);

        // The return value has no name: in parentheses, the compiler reports nameof(result) and nameof(result.Length) as it does for field.
        ExpressionSyntax Replacement = IsNameOfArgument(keyword) ? SyntaxFactory.ParenthesizedExpression(Reference) : Reference;

        return Replacement.WithTriviaFrom(keyword);
    }

    // Roslyn parses result and @result as the same identifier: only the text of the token tells the keyword from the escaped name.
    private static bool IsResultKeyword(IdentifierNameSyntax name)
        => name.Identifier.Text == ResultKeyword && !IsMemberName(name) && !IsPropertyPatternName(name) && !SyntaxFacts.IsInTypeOnlyContext(name);

    // Roslyn parses qualified names only where a type or a namespace is expected, where result is an identifier.
    private static bool IsMemberName(IdentifierNameSyntax name) => name.Parent switch
    {
        MemberAccessExpressionSyntax MemberAccess => MemberAccess.Name == name,
        QualifiedNameSyntax or AliasQualifiedNameSyntax or MemberBindingExpressionSyntax or NameColonSyntax or NameEqualsSyntax => true,
        _ => false,
    };

    // The first name of an extended property pattern, as in { result.Length: 0 }, is a member of the matched value.
    private static bool IsPropertyPatternName(IdentifierNameSyntax name)
        => GetMemberAccessRoot(name).Parent is ExpressionColonSyntax;

    private static bool IsNameOfArgument(IdentifierNameSyntax name)
        => GetMemberAccessRoot(name).Parent is ArgumentSyntax { Parent: ArgumentListSyntax { Arguments.Count: 1, Parent: InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.Text: NameOfKeyword } } } };

    private static ExpressionSyntax GetMemberAccessRoot(ExpressionSyntax expression)
    {
        ExpressionSyntax Root = expression;

        while (Root.Parent is MemberAccessExpressionSyntax MemberAccess && MemberAccess.Expression == Root)
            Root = MemberAccess;

        return Root;
    }

    private static LocalDeclarationStatementSyntax CreateLocalDeclaration(TypeSyntax type, string name, ExpressionSyntax value)
    {
        VariableDeclaratorSyntax Declarator = SyntaxFactory.VariableDeclarator(SyntaxFactory.Identifier(name)).WithInitializer(SyntaxFactory.EqualsValueClause(value));

        return SyntaxFactory.LocalDeclarationStatement(SyntaxFactory.VariableDeclaration(type, SyntaxFactory.SingletonSeparatedList(Declarator))).NormalizeWhitespace();
    }

    private static TypeSyntax? GetResultType(Compilation compilation, IMethodSymbol method)
        => GetReturnValueType(compilation, method) is ITypeSymbol ReturnValueType
            ? SyntaxFactory.ParseTypeName(ReturnValueType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
            : null;

    private static ITypeSymbol? GetReturnValueType(Compilation compilation, IMethodSymbol method)
    {
        ITypeSymbol ReturnType = method.ReturnType;

        bool HasNoReturnValue = method.ReturnsVoid || IsType(compilation, ReturnType, TaskName) || IsType(compilation, ReturnType, ValueTaskName);

        return HasNoReturnValue
            ? null
            : ReturnType is INamedTypeSymbol { TypeArguments.Length: 1 } NamedType && IsGenericTask(compilation, NamedType.OriginalDefinition)
            ? NamedType.TypeArguments[0]
            : ReturnType;
    }

    private static bool IsGenericTask(Compilation compilation, ITypeSymbol type)
        => IsType(compilation, type, $"{TaskName}`1") || IsType(compilation, type, $"{ValueTaskName}`1");

    private static bool IsType(Compilation compilation, ITypeSymbol type, string metadataName)
        => compilation.GetTypeByMetadataName(metadataName) is INamedTypeSymbol KnownType && SymbolEqualityComparer.Default.Equals(type, KnownType);
}
