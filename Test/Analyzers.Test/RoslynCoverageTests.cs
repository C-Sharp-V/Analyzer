namespace CSharpV.Analyzers.Test;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NUnit.Framework;

// These tests fail when a new version of Roslyn defines something that the analyzer doesn't know. Check how the analyzer must treat it, add tests for it, then add it to the right list.
[TestFixture]
internal sealed class RoslynCoverageTests
{
    private const string ExpressionSuffix = "Expression";

    // The kinds that code cannot name without an error, because they are obsolete or experimental. They are treated as ignored and as allowed.
    private static readonly string[] ObsoleteOperationList = ["CollectionElementInitializer"];

#if ROSLYN_5_12
    private static readonly string[] ExperimentalExpressionList = ["UnsafeExpression"];
#else
    private static readonly string[] ExperimentalExpressionList = [];
#endif

    // The members that GetDocumentableMembers returns and GetKindAndName names.
    private static readonly Type[] DocumentableMemberList =
    [
        typeof(ClassDeclarationSyntax),
        typeof(ConstructorDeclarationSyntax),
        typeof(ConversionOperatorDeclarationSyntax),
        typeof(DelegateDeclarationSyntax),
        typeof(DestructorDeclarationSyntax),
        typeof(EnumDeclarationSyntax),
        typeof(EnumMemberDeclarationSyntax),
        typeof(EventDeclarationSyntax),
        typeof(EventFieldDeclarationSyntax),
        typeof(ExtensionBlockDeclarationSyntax),
        typeof(FieldDeclarationSyntax),
        typeof(IndexerDeclarationSyntax),
        typeof(InterfaceDeclarationSyntax),
        typeof(MethodDeclarationSyntax),
        typeof(OperatorDeclarationSyntax),
        typeof(PropertyDeclarationSyntax),
        typeof(RecordDeclarationSyntax),
        typeof(StructDeclarationSyntax),
#if ROSLYN_5_12
        typeof(UnionDeclarationSyntax),
#endif
    ];

    // The members that cannot have a documentation comment.
    private static readonly Type[] IgnoredMemberList =
    [
        typeof(FileScopedNamespaceDeclarationSyntax),
        typeof(GlobalStatementSyntax),
        typeof(IncompleteMemberSyntax),
        typeof(NamespaceDeclarationSyntax),
    ];

    // The operations that call a member or throw an exception, in GetCalledMethods or GetThrownTypes.
    private static readonly OperationKind[] HandledOperationList =
    [
        OperationKind.ArrayCreation,
        OperationKind.ArrayElementReference,
        OperationKind.Await,
        OperationKind.Binary,
        OperationKind.CollectionExpression,
        OperationKind.CompoundAssignment,
        OperationKind.Conversion,
        OperationKind.DeconstructionAssignment,
        OperationKind.Decrement,
        OperationKind.DynamicIndexerAccess,
        OperationKind.DynamicInvocation,
        OperationKind.DynamicMemberReference,
        OperationKind.DynamicObjectCreation,
        OperationKind.EventAssignment,
        OperationKind.EventReference,
        OperationKind.FieldReference,
        OperationKind.FunctionPointerInvocation,
        OperationKind.ImplicitIndexerReference,
        OperationKind.Increment,
        OperationKind.InlineArrayAccess,
        OperationKind.Invocation,
        OperationKind.ListPattern,
        OperationKind.Lock,
        OperationKind.Loop,
        OperationKind.MethodReference,
        OperationKind.ObjectCreation,
        OperationKind.PropertyReference,
        OperationKind.RecursivePattern,
        OperationKind.SimpleAssignment,
        OperationKind.SlicePattern,
        OperationKind.Spread,
        OperationKind.SwitchExpression,
        OperationKind.Throw,
        OperationKind.TupleBinary,
        OperationKind.TypeParameterObjectCreation,
        OperationKind.Unary,
        OperationKind.Using,
        OperationKind.UsingDeclaration,
        OperationKind.With,
    ];

    // The operations that call and throw nothing by themselves, that only exist in a control flow graph or in Visual Basic, or whose calls are exposed by other operations.
    private static readonly OperationKind[] IgnoredOperationList =
    [
        OperationKind.AddressOf,
        OperationKind.AnonymousFunction,
        OperationKind.AnonymousObjectCreation,
        OperationKind.Argument,
        OperationKind.ArrayInitializer,
        OperationKind.Attribute,
        OperationKind.BinaryPattern,
        OperationKind.Block,
        OperationKind.Branch,
        OperationKind.CaseClause,
        OperationKind.CatchClause,
        OperationKind.CaughtException,
        OperationKind.CoalesceAssignment,
        OperationKind.Conditional,
        OperationKind.ConditionalAccess,
        OperationKind.ConditionalAccessInstance,
        OperationKind.ConstantPattern,
        OperationKind.ConstructorBody,
        OperationKind.DeclarationExpression,
        OperationKind.DeclarationPattern,
        OperationKind.DefaultValue,
        OperationKind.DelegateCreation,
        OperationKind.Discard,
        OperationKind.DiscardPattern,
        OperationKind.Empty,
        OperationKind.End,
        OperationKind.ExpressionStatement,
        OperationKind.FieldInitializer,
        OperationKind.FlowAnonymousFunction,
        OperationKind.FlowCapture,
        OperationKind.FlowCaptureReference,
        OperationKind.InstanceReference,
        OperationKind.InterpolatedString,
        OperationKind.InterpolatedStringAddition,
        OperationKind.InterpolatedStringAppendFormatted,
        OperationKind.InterpolatedStringAppendInvalid,
        OperationKind.InterpolatedStringAppendLiteral,
        OperationKind.InterpolatedStringHandlerArgumentPlaceholder,
        OperationKind.InterpolatedStringHandlerCreation,
        OperationKind.InterpolatedStringText,
        OperationKind.Invalid,
        OperationKind.IsNull,
        OperationKind.IsPattern,
        OperationKind.IsType,
        OperationKind.Labeled,
        OperationKind.Literal,
        OperationKind.LocalFunction,
        OperationKind.LocalReference,
        OperationKind.MemberInitializer,
        OperationKind.MethodBody,
        OperationKind.NameOf,
        OperationKind.NegatedPattern,
        OperationKind.ObjectOrCollectionInitializer,
        OperationKind.OmittedArgument,
        OperationKind.ParameterInitializer,
        OperationKind.ParameterReference,
        OperationKind.Parenthesized,
        OperationKind.PropertyInitializer,
        OperationKind.PropertySubpattern,
        OperationKind.RaiseEvent,
        OperationKind.Range,
        OperationKind.ReDim,
        OperationKind.ReDimClause,
        OperationKind.RelationalPattern,
        OperationKind.Return,
        OperationKind.SizeOf,
        OperationKind.StaticLocalInitializationSemaphore,
        OperationKind.Stop,
        OperationKind.Switch,
        OperationKind.SwitchCase,
        OperationKind.SwitchExpressionArm,
        OperationKind.TranslatedQuery,
        OperationKind.Try,
        OperationKind.Tuple,
        OperationKind.TypeOf,
        OperationKind.TypePattern,
        OperationKind.Utf8String,
        OperationKind.VariableDeclaration,
        OperationKind.VariableDeclarationGroup,
        OperationKind.VariableDeclarator,
        OperationKind.VariableInitializer,
        OperationKind.YieldBreak,
        OperationKind.YieldReturn,
#if ROSLYN_5_12
        OperationKind.CollectionExpressionElementsPlaceholder,
#endif
    ];

    // The operations that can call a member, such as ToString in an interpolation, and that ThrowSearch does not handle yet.
    private static readonly OperationKind[] MissedOperationList =
    [
        OperationKind.Coalesce,
        OperationKind.Interpolation,
        OperationKind.None,
    ];

    // The expressions that HasSideEffect rejects in a condition.
    private static readonly SyntaxKind[] SideEffectExpressionList =
    [
        SyntaxKind.AddAssignmentExpression,
        SyntaxKind.AndAssignmentExpression,
        SyntaxKind.AwaitExpression,
        SyntaxKind.CoalesceAssignmentExpression,
        SyntaxKind.DivideAssignmentExpression,
        SyntaxKind.ExclusiveOrAssignmentExpression,
        SyntaxKind.ImplicitStackAllocArrayCreationExpression,
        SyntaxKind.LeftShiftAssignmentExpression,
        SyntaxKind.ModuloAssignmentExpression,
        SyntaxKind.MultiplyAssignmentExpression,
        SyntaxKind.OrAssignmentExpression,
        SyntaxKind.PostDecrementExpression,
        SyntaxKind.PostIncrementExpression,
        SyntaxKind.PreDecrementExpression,
        SyntaxKind.PreIncrementExpression,
        SyntaxKind.RightShiftAssignmentExpression,
        SyntaxKind.SimpleAssignmentExpression,
        SyntaxKind.StackAllocArrayCreationExpression,
        SyntaxKind.SubtractAssignmentExpression,
        SyntaxKind.ThrowExpression,
        SyntaxKind.UnsignedRightShiftAssignmentExpression,
    ];

    // The expressions that HasSideEffect accepts, either because they have no side effect by themselves, or because it cannot be known, such as for an invocation.
    private static readonly SyntaxKind[] AllowedExpressionList =
    [
        SyntaxKind.AddExpression,
        SyntaxKind.AddressOfExpression,
        SyntaxKind.AnonymousMethodExpression,
        SyntaxKind.AnonymousObjectCreationExpression,
        SyntaxKind.ArgListExpression,
        SyntaxKind.ArrayCreationExpression,
        SyntaxKind.ArrayInitializerExpression,
        SyntaxKind.AsExpression,
        SyntaxKind.BaseExpression,
        SyntaxKind.BitwiseAndExpression,
        SyntaxKind.BitwiseNotExpression,
        SyntaxKind.BitwiseOrExpression,
        SyntaxKind.CastExpression,
        SyntaxKind.CharacterLiteralExpression,
        SyntaxKind.CheckedExpression,
        SyntaxKind.CoalesceExpression,
        SyntaxKind.CollectionExpression,
        SyntaxKind.CollectionInitializerExpression,
        SyntaxKind.ComplexElementInitializerExpression,
        SyntaxKind.ConditionalAccessExpression,
        SyntaxKind.ConditionalExpression,
        SyntaxKind.DeclarationExpression,
        SyntaxKind.DefaultExpression,
        SyntaxKind.DefaultLiteralExpression,
        SyntaxKind.DivideExpression,
        SyntaxKind.ElementAccessExpression,
        SyntaxKind.ElementBindingExpression,
        SyntaxKind.EqualsExpression,
        SyntaxKind.ExclusiveOrExpression,
        SyntaxKind.FalseLiteralExpression,
        SyntaxKind.FieldExpression,
        SyntaxKind.GreaterThanExpression,
        SyntaxKind.GreaterThanOrEqualExpression,
        SyntaxKind.ImplicitArrayCreationExpression,
        SyntaxKind.ImplicitObjectCreationExpression,
        SyntaxKind.IndexExpression,
        SyntaxKind.InterpolatedStringExpression,
        SyntaxKind.InvocationExpression,
        SyntaxKind.IsExpression,
        SyntaxKind.IsPatternExpression,
        SyntaxKind.LeftShiftExpression,
        SyntaxKind.LessThanExpression,
        SyntaxKind.LessThanOrEqualExpression,
        SyntaxKind.LogicalAndExpression,
        SyntaxKind.LogicalNotExpression,
        SyntaxKind.LogicalOrExpression,
        SyntaxKind.MakeRefExpression,
        SyntaxKind.MemberBindingExpression,
        SyntaxKind.ModuloExpression,
        SyntaxKind.MultiplyExpression,
        SyntaxKind.NotEqualsExpression,
        SyntaxKind.NullLiteralExpression,
        SyntaxKind.NumericLiteralExpression,
        SyntaxKind.ObjectCreationExpression,
        SyntaxKind.ObjectInitializerExpression,
        SyntaxKind.OmittedArraySizeExpression,
        SyntaxKind.ParenthesizedExpression,
        SyntaxKind.ParenthesizedLambdaExpression,
        SyntaxKind.PointerIndirectionExpression,
        SyntaxKind.PointerMemberAccessExpression,
        SyntaxKind.QueryExpression,
        SyntaxKind.RangeExpression,
        SyntaxKind.RefExpression,
        SyntaxKind.RefTypeExpression,
        SyntaxKind.RefValueExpression,
        SyntaxKind.RightShiftExpression,
        SyntaxKind.SimpleLambdaExpression,
        SyntaxKind.SimpleMemberAccessExpression,
        SyntaxKind.SizeOfExpression,
        SyntaxKind.StringLiteralExpression,
        SyntaxKind.SubtractExpression,
        SyntaxKind.SuppressNullableWarningExpression,
        SyntaxKind.SwitchExpression,
        SyntaxKind.ThisExpression,
        SyntaxKind.TrueLiteralExpression,
        SyntaxKind.TupleExpression,
        SyntaxKind.TypeOfExpression,
        SyntaxKind.UnaryMinusExpression,
        SyntaxKind.UnaryPlusExpression,
        SyntaxKind.UncheckedExpression,
        SyntaxKind.UnsignedRightShiftExpression,
        SyntaxKind.Utf8StringLiteralExpression,
        SyntaxKind.WithExpression,
        SyntaxKind.WithInitializerExpression,
    ];

    [Test]
    public void TestAllMemberDeclarationsAreKnown()
    {
        IEnumerable<Type> MemberList = typeof(MemberDeclarationSyntax).Assembly.GetExportedTypes().Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(MemberDeclarationSyntax)));

        Assert.That(MemberList, Is.EquivalentTo([.. DocumentableMemberList, .. IgnoredMemberList]));
    }

    [Test]
    public void TestAllOperationsAreKnown()
    {
        // Some kinds have two names for the same value.
        IEnumerable<string> OperationList = GetNames([.. Enum.GetValues<OperationKind>().Distinct()]);
        IEnumerable<string> KnownList = [.. GetNames([.. HandledOperationList, .. IgnoredOperationList, .. MissedOperationList]), .. ObsoleteOperationList];

        Assert.That(OperationList, Is.EquivalentTo(KnownList));
    }

    [Test]
    public void TestAllExpressionsAreKnown()
    {
        IEnumerable<string> ExpressionList = GetNames(Enum.GetValues<SyntaxKind>()).Where(name => name.EndsWith(ExpressionSuffix, StringComparison.Ordinal));
        IEnumerable<string> KnownList = [.. GetNames([.. SideEffectExpressionList, .. AllowedExpressionList]), .. ExperimentalExpressionList];

        Assert.That(ExpressionList, Is.EquivalentTo(KnownList));
    }

    private static IEnumerable<string> GetNames<T>(T[] kinds)
        where T : struct, Enum
        => kinds.Select(kind => kind.ToString());
}
