extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class MalformedPostconditionTests
{
    private const string Id = "CSV2005";

    [Test]
    public async Task TestReportsMissingCondition()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <{|#0:postcondition|}>The result is not negative.</postcondition>
                public static int Square(int value) => value * value;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition is missing the 'condition' attribute")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsUnknownAttribute()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <postcondition condition="result >= 0" {|#0:cref="System.ArgumentException"|}>The result is not negative.</postcondition>
                public static int Square(int value) => value * value;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition has an unknown 'cref' attribute")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresWellFormedPostcondition()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <postcondition condition="result >= 0">The result is not negative.</postcondition>
                public static int Square(int value) => value * value;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // The accessor attribute is allowed whatever the member and the value: CSV2011 checks them.
    [Test]
    public async Task TestIgnoresAccessorAttribute()
    {
        const string Source = """
            namespace Sample;

            public class Records
            {
                /// <postcondition accessor="get" condition="true">The count is not negative.</postcondition>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsUnknownAttributeWithAccessor()
    {
        const string Source = """
            namespace Sample;

            public class Records
            {
                /// <postcondition condition="true" accessor="get" {|#0:access="set"|}>The count is not negative.</postcondition>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition has an unknown 'access' attribute")).ConfigureAwait(false);
    }
}
