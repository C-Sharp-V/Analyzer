extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class MalformedPreconditionTests
{
    private const string Id = "CSV2001";

    [Test]
    public async Task TestReportsMissingCondition()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <{|#0:precondition|} cref="System.ArgumentNullException">x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition is missing the 'condition' attribute")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsMissingException()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <{|#0:precondition|} condition="x is not null">x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition is missing the 'cref' attribute")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsOnlyUnknownAttribute()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <precondition {|#0:condtion="x is not null"|} cref="System.ArgumentNullException">x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition has an unknown 'condtion' attribute")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresEmptyCondition()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <precondition condition="" cref="System.ArgumentNullException">x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresWellFormedPrecondition()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <precondition condition="x is not null" cref="System.ArgumentNullException">x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPrefixedAttribute()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <precondition condition="x is not null" cref="System.ArgumentNullException" {|#0:xml:lang="en"|}>x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition has an unknown 'xml:lang' attribute")).ConfigureAwait(false);
    }

    // The condition of a precondition without an exception is not checked.
    [Test]
    public async Task TestReportsOnlyMissingException()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <{|#0:precondition|} condition="x is whatever">x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition is missing the 'cref' attribute")).ConfigureAwait(false);
    }

    // The exception type and the condition of a malformed precondition are not checked.
    [Test]
    public async Task TestReportsOnlyMalformedPrecondition()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <precondition condition="x is whatever" cref="System.Exception" {|#0:xml:lang="en"|}>x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition has an unknown 'xml:lang' attribute")).ConfigureAwait(false);
    }

    // The accessor attribute is allowed whatever the member and the value: CSV2011 checks them.
    [Test]
    public async Task TestIgnoresAccessorAttribute()
    {
        const string Source = """
            namespace Sample;

            public class Records
            {
                /// <precondition condition="value >= 0" accessor="set" cref="System.ArgumentOutOfRangeException">The count must not be negative.</precondition>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsMissingAttributeWithAccessor()
    {
        const string Source = """
            namespace Sample;

            public class Records
            {
                /// <{|#0:precondition|} condition="value >= 0" accessor="set">The count must not be negative.</precondition>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition is missing the 'cref' attribute")).ConfigureAwait(false);
    }
}
