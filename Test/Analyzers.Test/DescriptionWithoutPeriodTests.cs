extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class DescriptionWithoutPeriodTests
{
    private const string Id = "CSV2007";

    [Test]
    public async Task TestReportsPreconditionWithoutPeriod()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <{|#0:precondition|} condition="x is not null" cref="System.ArgumentNullException">x must not be null</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition description should end with a period")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsInvariantWithoutPeriod()
    {
        const string Source = """
            namespace Sample;

            /// <{|#0:invariant|} condition="Count >= 0">The count is not negative</invariant>
            public class Reader
            {
                /// <summary>Gets the number of records read.</summary>
                public int Count { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant description should end with a period")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPostconditionEndingWithElement()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <{|#0:postcondition|} condition="result >= 0">The result is never <see cref="float.NaN"/></postcondition>
                public static float Square(float value) => float.IsNaN(value) ? 0 : value * value;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Postcondition description should end with a period")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresMultiLineDescriptionWithPeriod()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <postcondition condition="result >= 0">
                /// The result is never <see cref="float.NaN"/> and is non-negative.
                /// </postcondition>
                public static float Square(float value) => float.IsNaN(value) ? 0 : value * value;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresEmptyDescription()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <precondition condition="x is not null" cref="System.ArgumentNullException" />
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("<![CDATA[x must not be null.]]>")]
    [TestCase("x must not be null.<!-- The check is cheap. -->")]
    [TestCase("x must not be null.<![CDATA[ ]]>")]
    public async Task TestIgnoresDescriptionEndingWithPeriod(string description)
    {
        string Source = $$"""
            namespace Sample;

            public static class Checks
            {
                /// <precondition condition="x is not null" cref="System.ArgumentNullException">{{description}}</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("<![CDATA[x must not be null]]>")]
    [TestCase("x must not be null<![CDATA[]]>")]
    [TestCase("x must not be <see cref=\"System.Object\"/> ")]
    public async Task TestReportsDescriptionNotEndingWithPeriod(string description)
    {
        string Source = $$"""
            namespace Sample;

            public static class Checks
            {
                /// <{|#0:precondition|} condition="x is not null" cref="System.ArgumentNullException">{{description}}</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition description should end with a period")).ConfigureAwait(false);
    }
}
