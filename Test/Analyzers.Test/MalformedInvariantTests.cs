extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class MalformedInvariantTests
{
    private const string Id = "CSV2013";

    [Test]
    public async Task TestReportsMissingCondition()
    {
        const string Source = """
            namespace Sample;

            /// <{|#0:invariant|}>The count is not negative.</invariant>
            public class Reader
            {
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant is missing the 'condition' attribute")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsUnknownAttribute()
    {
        const string Source = """
            namespace Sample;

            /// <invariant condition="Count >= 0" {|#0:cref="System.ArgumentException"|}>The count is not negative.</invariant>
            public class Reader
            {
                /// <summary>Gets the number of records read.</summary>
                public int Count { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant has an unknown 'cref' attribute")).ConfigureAwait(false);
    }

    // Unlike the contract tags, an invariant applies to a type and has no accessor attribute.
    [Test]
    public async Task TestReportsAccessorAttribute()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:accessor="get"|} condition="Count >= 0">The count is not negative.</invariant>
            public class Reader
            {
                /// <summary>Gets the number of records read.</summary>
                public int Count { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant has an unknown 'accessor' attribute")).ConfigureAwait(false);
    }

    // A malformed tag is not examined further: its condition, which would be invalid, is not reported.
    [Test]
    public async Task TestDoesNotCheckConditionOfMalformedTag()
    {
        const string Source = """
            namespace Sample;

            /// <invariant condition="Count is whatever" {|#0:cref="System.ArgumentException"|}>The count is not negative.</invariant>
            public class Reader
            {
                /// <summary>Gets the number of records read.</summary>
                public int Count { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant has an unknown 'cref' attribute")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresWellFormedInvariant()
    {
        const string Source = """
            namespace Sample;

            /// <invariant condition="Count >= 0">The count is not negative.</invariant>
            public class Reader
            {
                /// <summary>Gets the number of records read.</summary>
                public int Count { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }
}
