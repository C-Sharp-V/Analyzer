extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class InvalidInvariantConditionTests
{
    private const string Id = "CSV2014";

    [Test]
    public async Task TestReportsInvalidExpression()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="Count is whatever"|}>The count is valid.</invariant>
            public class Reader
            {
                /// <summary>Gets the number of records read.</summary>
                public int Count { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'Count is whatever' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresMemberNamedOld()
    {
        const string Source = """
            namespace Sample;

            /// <invariant condition="old >= 0 &amp;&amp; @old >= 0">The old count is not negative.</invariant>
            public class Reader
            {
                /// <summary>Gets the old number of records read.</summary>
                public int old { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsUnparsableExpression()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="Count >="|}>The count is valid.</invariant>
            public class Reader
            {
                /// <summary>Gets the number of records read.</summary>
                public int Count { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'Count >=' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsUnknownName()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="Cuont >= 0"|}>The count is not negative.</invariant>
            public class Reader
            {
                /// <summary>Gets the number of records read.</summary>
                public int Count { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'Cuont >= 0' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsNonBooleanCondition()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="Count + 1"|}>The count is valid.</invariant>
            public class Reader
            {
                /// <summary>Gets the number of records read.</summary>
                public int Count { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'Count + 1' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsSideEffect()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="Count++ >= 0"|}>The count is not negative.</invariant>
            public class Reader
            {
                /// <summary>Gets the number of records read.</summary>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'Count++ >= 0' is not a valid condition")).ConfigureAwait(false);
    }

    // An unassigned variable is an error in an invariant, unlike the out parameters and the structure that a postcondition describes.
    [Test]
    public async Task TestReportsUnassignedField()
    {
        const string Source = """
            namespace Sample;

            public struct Point
            {
                public int X;
            }

            /// <invariant {|#0:condition="Other is Point p || p.X > 0"|}>The point is valid.</invariant>
            public sealed class Holder
            {
                /// <summary>Gets the other value.</summary>
                public object Other { get; } = new();
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'Other is Point p || p.X > 0' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsBase()
    {
        const string Source = """
            namespace Sample;

            public class Reader
            {
                /// <summary>Gets the number of records read.</summary>
                public int Count { get; }
            }

            /// <invariant {|#0:condition="base.Count >= 0"|}>The count is not negative.</invariant>
            public class FileReader : Reader
            {
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'base.Count >= 0' is not a valid condition")).ConfigureAwait(false);
    }

    // There is no return value: result is an ordinary identifier, unknown here.
    [Test]
    public async Task TestReportsResult()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="result >= 0"|}>The result is not negative.</invariant>
            public class Reader
            {
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'result >= 0' is not a valid condition")).ConfigureAwait(false);
    }

    // As in a precondition, result is an ordinary identifier, which can be a member of the type.
    [Test]
    public async Task TestAcceptsMemberNamedResult()
    {
        const string Source = """
            namespace Sample;

            /// <invariant condition="result >= 0">The result is not negative.</invariant>
            public class Reader
            {
                private readonly int result;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    // An invariant is a property of the instances of the type, and can use members of any accessibility.
    [Test]
    public async Task TestAcceptsPrivateMember()
    {
        const string Source = """
            namespace Sample;

            /// <invariant condition="Capacity > 0 &amp;&amp; IsValid(Capacity)">The capacity is positive.</invariant>
            public class Reader
            {
                private readonly int Capacity = 1;

                private static bool IsValid(int value) => value < 1000;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestAcceptsStructAndRecord()
    {
        const string Source = """
            namespace Sample;

            /// <invariant condition="Count >= 0">The count is not negative.</invariant>
            public readonly struct Range
            {
                /// <summary>Gets the number of items.</summary>
                public int Count { get; }
            }

            /// <invariant condition="Name.Length > 0">The name is not empty.</invariant>
            /// <invariant condition="Version >= 0">The version is not negative.</invariant>
            public record Contract(string Name, int Version);
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    // The contract tags of a type with a primary constructor apply to the constructor, and its invariants to the type.
    [Test]
    public async Task TestAcceptsInvariantWithPrimaryConstructorContract()
    {
        const string Source = """
            namespace Sample;

            /// <precondition condition="name.Length > 0" cref="System.ArgumentException">The name is not empty.</precondition>
            /// <invariant condition="Name.Length > 0">The name is not empty.</invariant>
            public class Person(string name)
            {
                /// <summary>Gets the name of the person.</summary>
                public string Name { get; } = name;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsEachInvalidInvariantOfPartialType()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="Cuont >= 0"|}>The count is not negative.</invariant>
            public partial class Reader
            {
                /// <summary>Gets the number of records read.</summary>
                public int Count { get; }
            }

            /// <invariant {|#1:condition="Nmae.Length > 0"|}>The name is not empty.</invariant>
            public partial class Reader
            {
                /// <summary>Gets the name of the reader.</summary>
                public string Name { get; } = "Reader";
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'Cuont >= 0' is not a valid condition"),
            AnalyzerVerifier.Diagnostic(Id, 1, "Invariant 'Nmae.Length > 0' is not a valid condition")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestAcceptsInvariantOfNestedType()
    {
        const string Source = """
            namespace Sample;

            public class Outer
            {
                /// <invariant condition="Count >= 0">The count is not negative.</invariant>
                public class Inner
                {
                    /// <summary>Gets the number of items.</summary>
                    public int Count { get; }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    // Without the C#V compiler, conditions are not checked.
    [Test]
    public async Task TestIgnoresInvalidConditionWithoutCSharpV()
    {
        const string Source = """
            namespace Sample;

            /// <invariant condition="Count is whatever">The count is valid.</invariant>
            public class Reader
            {
                /// <summary>Gets the number of records read.</summary>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }
}
