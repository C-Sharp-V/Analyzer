extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class InvalidExceptionTypeTests
{
    private const string Id = "CSV2003";

    [Test]
    public async Task TestReportsTypeNotDerivedFromArgumentException()
    {
        const string Source = """
            using System;

            namespace Sample;

            public static class Checks
            {
                /// <precondition condition="x is not null" {|#0:exception="Exception"|}>x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition exception type 'Exception' does not derive from 'ArgumentException'")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsTypeLessAccessibleThanMethod()
    {
        const string Source = """
            using System;

            namespace Sample;

            internal class InvalidCountException : ArgumentException
            {
            }

            public static class Records
            {
                /// <precondition condition="count >= 0" {|#0:exception="InvalidCountException"|}>The count must not be negative.</precondition>
                public static void ReadRecords(int count)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition exception type 'InvalidCountException' is less accessible than method 'ReadRecords'")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsProtectedTypeInInternalType()
    {
        const string Source = """
            using System;

            namespace Sample;

            internal class Records
            {
                protected class InvalidCountException : ArgumentException
                {
                }

                /// <precondition condition="count >= 0" {|#0:exception="InvalidCountException"|}>The count must not be negative.</precondition>
                protected internal void ReadRecords(int count)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition exception type 'InvalidCountException' is less accessible than method 'ReadRecords'")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresDerivedType()
    {
        const string Source = """
            namespace Sample;

            public static class Records
            {
                /// <precondition condition="count >= 0" exception="System.ArgumentOutOfRangeException">The count must not be negative.</precondition>
                public static void ReadRecords(int count)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresInternalTypeOnInternalMethod()
    {
        const string Source = """
            using System;

            namespace Sample;

            internal class InvalidCountException : ArgumentException
            {
            }

            internal static class Records
            {
                /// <precondition condition="count >= 0" exception="InvalidCountException">The count must not be negative.</precondition>
                public static void ReadRecords(int count)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }
}
