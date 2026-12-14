namespace CSharpV.Analyzers;

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <content>
/// Reports invalid conditions in contract tags (CSV2004 and CSV2006).
/// </content>
public sealed partial class ContractTagAnalyzer
{
    private const string ResultKeyword = "result";
    private const string NameOfKeyword = "nameof";
    private const string ReturnValueVariableName = "CSharpV_Result";
    private const string ConditionVariableName = "CSharpV_Condition";
    private const string TaskName = "System.Threading.Tasks.Task";
    private const string ValueTaskName = "System.Threading.Tasks.ValueTask";

    private static void AddConditions(SemanticModelAnalysisContext context, ContractTag tag, ImmutableArray<CodeMember> coveredList, List<ContractCondition> conditionList)
    {
        // A tag whose accessor attribute selects no accessor applies to no code member, and its condition is not checked.
        if (coveredList.Length == 0)
            return;

        // ! If we reach this step, the tag is always a text attribute.
        XmlAttributeSyntax TagAttribute = tag.FindAttribute(ContractTag.ConditionAttributeName)!;
        Debug.Assert(TagAttribute is XmlTextAttributeSyntax, "If we reach this step, the tag is always a text attribute");
        XmlTextAttributeSyntax Attribute = (XmlTextAttributeSyntax)TagAttribute;

        string Text = ContractTag.GetValue(Attribute);
        bool IsPostcondition = tag.Kind == ContractTagKind.Postcondition;
        ParseOptions Options = IsPostcondition ? GetPostconditionOptions(Attribute.SyntaxTree.Options) : Attribute.SyntaxTree.Options;
        ExpressionSyntax Expression = SyntaxFactory.ParseExpression(Text, options: Options, consumeFullText: true);

        if (UsesUnknownOperator(Expression, IsPostcondition))
            return;

        if (HasSyntaxError(Expression) || (IsPostcondition && (DeclaresKeywordVariable(Expression) || HasInvalidOldOperand(Expression))))
        {
            ReportInvalidCondition(context, Attribute, Text, IsPostcondition);
            return;
        }

        // A condition that applies to several accessors is checked against each of them.
        foreach (CodeMember Member in coveredList)
            conditionList.Add(new ContractCondition(Member, Attribute, Text, Expression, IsPostcondition));
    }

    private static bool HasSyntaxError(ExpressionSyntax expression)
        => expression.GetDiagnostics().Any(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);

    private static void ReportInvalidCondition(SemanticModelAnalysisContext context, XmlTextAttributeSyntax attribute, string text, bool isPostcondition)
    {
        DiagnosticDescriptor Descriptor = isPostcondition ? Descriptors.InvalidPostconditionCondition : Descriptors.InvalidPreconditionCondition;
        context.ReportDiagnostic(Diagnostic.Create(Descriptor, attribute.GetLocation(), text));
    }

    private static void ValidateConditions(SemanticModelAnalysisContext context, List<ContractCondition> conditionList, List<InvariantCondition> invariantList)
    {
        if (conditionList.Count == 0 && invariantList.Count == 0)
            return;

        SemanticModel BoundModel = BindConditions(context.SemanticModel, conditionList, invariantList, context.CancellationToken);
        SyntaxNode BoundRoot = BoundModel.SyntaxTree.GetRoot(context.CancellationToken);

        // A condition checked against several accessors is reported once.
        foreach (IGrouping<XmlTextAttributeSyntax, ContractCondition> Group in conditionList.GroupBy(condition => condition.Attribute))
            ValidateTagConditions(context, BoundModel, BoundRoot, [.. Group]);

        foreach (InvariantCondition Invariant in invariantList)
            ValidateInvariant(context, BoundModel, Invariant, GetBoundExpression(BoundRoot, Invariant.Annotation));
    }

    private static void ValidateTagConditions(SemanticModelAnalysisContext context, SemanticModel boundModel, SyntaxNode boundRoot, List<ContractCondition> conditionList)
    {
        ContractCondition FirstCondition = conditionList[0];

        if (!conditionList.All(condition => IsValidCondition(boundModel, condition, GetBoundExpression(boundRoot, condition.Annotation), context.CancellationToken)))
        {
            ReportInvalidCondition(context, FirstCondition.Attribute, FirstCondition.Text, FirstCondition.IsPostcondition);
            return;
        }

        if (FirstCondition.IsPostcondition)
            ReportSameOldValues(context, boundModel, FirstCondition, GetBoundExpression(boundRoot, FirstCondition.Annotation), conditionList.All(condition => IsIterator(condition.Member.Symbol)));
    }

    private static ExpressionSyntax GetBoundExpression(SyntaxNode boundRoot, SyntaxAnnotation annotation)
    {
        SyntaxNode Node = boundRoot.GetAnnotatedNodes(annotation).FirstOrDefault();
        Debug.Assert(Node is ExpressionSyntax, "The node is created as an expression syntax");

        return (ExpressionSyntax)Node;
    }

    private static SemanticModel BindConditions(SemanticModel model, List<ContractCondition> conditionList, List<InvariantCondition> invariantList, CancellationToken cancellationToken)
    {
        Dictionary<SyntaxNode, BlockSyntax> BodyTable = [];
        Dictionary<SyntaxNode, List<MemberDeclarationSyntax>> SyntheticTable = [];

        foreach (IGrouping<CodeMember, ContractCondition> Group in conditionList.GroupBy(condition => condition.Member))
        {
            CodeMember Member = Group.Key;
            BlockSyntax Body = CreateConditionBody(model.Compilation, Member, Group);

            if (Member.Declaration is BaseMethodDeclarationSyntax Method)
                BodyTable.Add(Method, Body);
            else
                AddSyntheticMethod(SyntheticTable, Member, Body, cancellationToken);
        }

        foreach (IGrouping<TypeDeclarationSyntax, InvariantCondition> Group in invariantList.GroupBy(invariant => invariant.Type))
            AddInvariantMethod(SyntheticTable, Group.Key, CreateInvariantBody(Group));

        SyntaxTree Tree = model.SyntaxTree;
        SyntaxNode BoundRoot = Tree.GetRoot(cancellationToken).ReplaceNodes(BodyTable.Keys.Concat(SyntheticTable.Keys), (original, rewritten) => RewriteNode(original, rewritten, BodyTable, SyntheticTable));
        SyntaxTree BoundTree = Tree.WithRootAndOptions(BoundRoot, Tree.Options);
        Compilation BoundCompilation = model.Compilation.ReplaceSyntaxTree(Tree, BoundTree);

        return GetSemanticModel(BoundCompilation, BoundTree);
    }

    // A method or a constructor gets the conditions as its body, and a type gets the synthetic methods of its primary constructor and of its accessors.
    private static SyntaxNode RewriteNode(SyntaxNode original, SyntaxNode rewritten, Dictionary<SyntaxNode, BlockSyntax> bodyTable, Dictionary<SyntaxNode, List<MemberDeclarationSyntax>> syntheticTable)
    {
        SyntaxNode Result = rewritten;

        if (Result is BaseMethodDeclarationSyntax Method && bodyTable.TryGetValue(original, out BlockSyntax? Body))
            Result = ReplaceBody(Method, Body);

        if (Result is TypeDeclarationSyntax Type && syntheticTable.TryGetValue(original, out List<MemberDeclarationSyntax>? SyntheticList))
            Result = Type.AddMembers([.. SyntheticList]);

        return Result;
    }

#pragma warning disable RS1030 // Do not invoke Compilation.GetSemanticModel() method within a diagnostic analyzer: a speculative semantic model reports no binding error, so the conditions are bound in a copy of the tree with its own semantic model.
    private static SemanticModel GetSemanticModel(Compilation compilation, SyntaxTree tree)
        => compilation.GetSemanticModel(tree);
#pragma warning restore RS1030

    // The body of a constructor follows its constructor initializer, which is kept.
    private static BaseMethodDeclarationSyntax ReplaceBody(BaseMethodDeclarationSyntax method, BlockSyntax body)
    {
        // A method without a body is bound as if it had one, so the modifiers that forbid a body are removed.
        SyntaxTokenList ModifierList = SyntaxFactory.TokenList(method.Modifiers.Where(modifier => !modifier.IsKind(SyntaxKind.AbstractKeyword) && !modifier.IsKind(SyntaxKind.ExternKeyword)));

        return method.WithModifiers(ModifierList).WithBody(body).WithExpressionBody(null).WithSemicolonToken(default);
    }

    private static BlockSyntax CreateConditionBody(Compilation compilation, CodeMember member, IEnumerable<ContractCondition> conditions)
    {
        TypeSyntax? ResultType = GetResultType(compilation, member.Symbol);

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

    // As with a variable called field in a property accessor, a variable called result or old must be declared as @result or @old in a postcondition.
    private static bool DeclaresKeywordVariable(ExpressionSyntax expression)
        => expression.DescendantNodesAndSelf().Any(node => GetDeclaredIdentifier(node).Text is ResultKeyword or OldKeyword);

    // Roslyn parses x is T ? old y : z as the declaration of a variable called old of type T?. A pattern cannot have a nullable type, so this is never a declaration.
    private static SyntaxToken GetDeclaredIdentifier(SyntaxNode node) => node switch
    {
        ParameterSyntax Parameter => Parameter.Identifier,
        SingleVariableDesignationSyntax { Parent: not DeclarationPatternSyntax { Type: NullableTypeSyntax } } Designation => Designation.Identifier,
        FromClauseSyntax From => From.Identifier,
        LetClauseSyntax Let => Let.Identifier,
        JoinClauseSyntax Join => Join.Identifier,
        JoinIntoClauseSyntax JoinInto => JoinInto.Identifier,
        QueryContinuationSyntax Continuation => Continuation.Identifier,
        _ => default,
    };

    private static ExpressionSyntax ReplaceResultKeyword(ExpressionSyntax expression)
    {
        IEnumerable<ExpressionSyntax> KeywordList = expression.DescendantNodesAndSelf().OfType<ExpressionSyntax>().Where(IsResultKeyword);

        return expression.ReplaceNodes(KeywordList, (original, _) => CreateReturnValueReference(original));
    }

    // The C#V compiler parses the keyword as a node of its own, and Roslyn as an identifier.
    private static bool IsResultKeyword(ExpressionSyntax expression)
        => expression.IsKind(ResultExpressionKind) || (expression is IdentifierNameSyntax Name && IsResultIdentifier(Name));

    private static ExpressionSyntax CreateReturnValueReference(ExpressionSyntax keyword)
    {
        IdentifierNameSyntax Reference = SyntaxFactory.IdentifierName(ReturnValueVariableName);

        // The return value has no name: in parentheses, the compiler reports nameof(result) and nameof(result.Length) as it does for field.
        ExpressionSyntax Replacement = IsNameOfArgument(keyword) ? SyntaxFactory.ParenthesizedExpression(Reference) : Reference;

        return Replacement.WithTriviaFrom(keyword);
    }

    // Roslyn parses result and @result as the same identifier: only the text of the token tells the keyword from the escaped name.
    private static bool IsResultIdentifier(IdentifierNameSyntax name)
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

    private static bool IsNameOfArgument(ExpressionSyntax expression)
        => GetMemberAccessRoot(expression).Parent is ArgumentSyntax { Parent: ArgumentListSyntax { Arguments.Count: 1, Parent: InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.Text: NameOfKeyword } } } };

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

        return HasNoReturnValue ? null :
               ReturnType is INamedTypeSymbol { TypeArguments.Length: 1 } NamedType && IsGenericTask(compilation, NamedType.OriginalDefinition) ? NamedType.TypeArguments[0] :
               ReturnType;
    }

    private static bool IsGenericTask(Compilation compilation, ITypeSymbol type)
        => IsType(compilation, type, $"{TaskName}`1") || IsType(compilation, type, $"{ValueTaskName}`1");

    private static bool IsType(Compilation compilation, ITypeSymbol type, string metadataName)
        => compilation.GetTypeByMetadataName(metadataName) is INamedTypeSymbol KnownType && SymbolEqualityComparer.Default.Equals(type, KnownType);
}
