#if ROSLYN_5_12
extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;
using NoThrowViolationAnalyzer = Analyzers::CSharpV.Analyzers.NoThrowViolationAnalyzer;
using ObsoleteExceptionTagAnalyzer = Analyzers::CSharpV.Analyzers.ObsoleteExceptionTagAnalyzer;
using UndocumentedExceptionAnalyzer = Analyzers::CSharpV.Analyzers.UndocumentedExceptionAnalyzer;

[TestFixture]
internal sealed class UnionTests
{
    private const string NotSupportedId = "CSV2000";

    // The types that the compiler requires for a union, which the reference assemblies of the tests don't have.
    private const string UnionTypes = """
        namespace System.Runtime.CompilerServices
        {
            public sealed class UnionAttribute : System.Attribute
            {
            }

            public interface IUnion
            {
                object Value { get; }
            }
        }
        """;

    [TestCase("precondition", "condition=\"true\" cref=\"System.ArgumentException\"")]
    [TestCase("postcondition", "condition=\"true\"")]
    [TestCase("nothrow", "")]
    public async Task TestReportsContractTagOnUnion(string tag, string attributes)
    {
        string Source = $$"""
            namespace Sample;

            /// <{|#0:{{tag}}|} {{attributes}}>The value is valid.</{{tag}}>
            public union Number(int, string);
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            UnionTypes,
            LanguageVersion.CSharp15,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(NotSupportedId, 0, $"Tag '{tag}' is not supported on union 'Number', only on methods, constructors, properties and indexers")).ConfigureAwait(false);
    }

    [TestCase("public int Read() => 0;", "union member", "Read")]
    [TestCase("public Number(int first, int second) : this(first) { }", "union member", "Number")]
    [TestCase("public int Count => 0;", "union member", "Count")]
    [TestCase("public int this[int index] => index;", "union member", "this")]
    [TestCase("static Number() { }", "static constructor", "Number")]
    [TestCase("public static int Zero;", "field", "Zero")]
    [TestCase("public static Number operator +(Number a, Number b) => a;", "operator", "+")]
    public async Task TestReportsContractTagOnUnionMember(string member, string kind, string name)
    {
        string Source = $$"""
            namespace Sample;

            public union Number(int, string)
            {
                /// <{|#0:precondition|} condition="true" cref="System.ArgumentException">The arguments are valid.</precondition>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            UnionTypes,
            LanguageVersion.CSharp15,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(NotSupportedId, 0, $"Tag 'precondition' is not supported on {kind} '{name}', only on methods, constructors, properties and indexers")).ConfigureAwait(false);
    }

    // The tags are malformed, duplicated and combined with an exception tag, and their conditions are invalid, but only CSV2000 is reported.
    [Test]
    public async Task TestReportsOnlyNotSupportedOnUnionMember()
    {
        const string Source = """
            namespace Sample;

            public union Number(int, string)
            {
                /// <{|#0:precondition|} condition="unknown" cref="System.ArgumentException">No period</precondition>
                /// <{|#1:postcondition|}>No condition.</postcondition>
                /// <exception cref="System.InvalidOperationException">The number is closed.</exception>
                /// <{|#2:nothrow|}/>
                /// <{|#3:nothrow|}/>
                public int Read() => 0;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            UnionTypes,
            LanguageVersion.CSharp15,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(NotSupportedId, 0, "Tag 'precondition' is not supported on union member 'Read', only on methods, constructors, properties and indexers"),
            AnalyzerVerifier.Diagnostic(NotSupportedId, 1, "Tag 'postcondition' is not supported on union member 'Read', only on methods, constructors, properties and indexers"),
            AnalyzerVerifier.Diagnostic(NotSupportedId, 2, "Tag 'nothrow' is not supported on union member 'Read', only on methods, constructors, properties and indexers"),
            AnalyzerVerifier.Diagnostic(NotSupportedId, 3, "Tag 'nothrow' is not supported on union member 'Read', only on methods, constructors, properties and indexers")).ConfigureAwait(false);
    }

    // A type nested in a union is not a member of the union as far as contracts are concerned: its own contracts are supported.
    [Test]
    public async Task TestIgnoresTypeNestedInUnion()
    {
        const string Source = """
            namespace Sample;

            public union Number(int, string)
            {
                /// <precondition condition="count >= 0" cref="System.ArgumentException">The count must not be negative.</precondition>
                public class Parser(int count)
                {
                    /// <precondition condition="index >= 0" cref="System.ArgumentException">The index must not be negative.</precondition>
                    public int Read(int index) => count + index;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, UnionTypes, LanguageVersion.CSharp15, isCSharpV: true).ConfigureAwait(false);
    }

    // A custom union type is declared as a class or a structure, whose contracts are supported.
    [Test]
    public async Task TestIgnoresCustomUnionType()
    {
        const string Source = """
            namespace Sample;

            [System.Runtime.CompilerServices.Union]
            public struct Number : System.Runtime.CompilerServices.IUnion
            {
                /// <precondition condition="value >= 0" cref="System.ArgumentException">The value must not be negative.</precondition>
                public Number(int value) => Value = value;

                public Number(string value) => Value = value;

                /// <nothrow/>
                public object Value { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, UnionTypes, LanguageVersion.CSharp15, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsInvariantOnUnion()
    {
        const string Source = """
            namespace Sample;

            /// <{|#0:invariant|} condition="true">Always true.</invariant>
            public union Number(int, string)
            {
                /// <{|#1:invariant|} condition="true">Always true.</invariant>
                public int Read() => 0;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            UnionTypes,
            LanguageVersion.CSharp15,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic("CSV2012", 0, "Tag 'invariant' is not supported on union 'Number', only on classes and structures"),
            AnalyzerVerifier.Diagnostic("CSV2012", 1, "Tag 'invariant' is not supported on method 'Read', only on classes and structures")).ConfigureAwait(false);
    }

    // The exception tag is a standard tag: its accessor attribute is checked in a union as in other types.
    [Test]
    public async Task TestChecksAccessorOfExceptionTagInUnion()
    {
        const string Source = """
            namespace Sample;

            public union Number(int, string)
            {
                /// <exception cref="System.InvalidOperationException" accessor="get">The number is closed.</exception>
                public int Count => 0;

                /// <exception cref="System.InvalidOperationException" {|#0:accessor="set"|}>The number is closed.</exception>
                public int Size => 0;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            UnionTypes,
            LanguageVersion.CSharp15,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV2011", 0, "Property 'Size' has no 'set' or 'init' accessor")).ConfigureAwait(false);
    }

    // The tag would have to be replaced with a precondition, which is not supported in a union.
    [Test]
    public async Task TestIgnoresObsoleteExceptionTagInUnion()
    {
        const string Source = """
            namespace Sample;

            public union Number(int, string)
            {
                /// <exception cref="System.ArgumentException">The index is negative.</exception>
                public int Read(int index) => index >= 0 ? index : throw new System.ArgumentException("Negative");
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ObsoleteExceptionTagAnalyzer>(Source, UnionTypes, LanguageVersion.CSharp15, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresNoThrowViolationInUnion()
    {
        const string Source = """
            namespace Sample;

            public union Number(int, string)
            {
                /// <nothrow/>
                public int Read() => throw new System.InvalidOperationException();
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(Source, UnionTypes, LanguageVersion.CSharp15, isCSharpV: false).ConfigureAwait(false);
    }

    // The standard diagnostics don't depend on contracts, and are reported in a union too.
    [Test]
    public async Task TestReportsUndocumentedExceptionInUnion()
    {
        const string Source = """
            namespace Sample;

            public union Number(int, string)
            {
                /// <summary>Gets the count.</summary>
                public int Count => {|#0:throw new System.InvalidOperationException()|};
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            UnionTypes,
            LanguageVersion.CSharp15,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV1001", 0, "Getter of property 'Count' may throw 'InvalidOperationException', which is not documented")).ConfigureAwait(false);
    }
}
#endif
