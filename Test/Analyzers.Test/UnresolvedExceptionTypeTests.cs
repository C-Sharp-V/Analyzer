extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class UnresolvedExceptionTypeTests
{
    private const string Id = "CSV2002";

    [Test]
    public async Task TestReportsUnknownType()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <precondition condition="x is not null" {|#0:exception="SomeException"|}>x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition exception type 'SomeException' could not be resolved")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsInvalidTypeName()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <precondition condition="x is not null" {|#0:exception="System..ArgumentException"|}>x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition exception type 'System..ArgumentException' could not be resolved")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresTypeResolvedWithUsing()
    {
        const string Source = """
            using System;

            namespace Sample;

            public static class Checks
            {
                /// <precondition condition="x is not null" exception="ArgumentNullException">x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("InvalidValueException{T}")]
    [TestCase("InvalidValueException&lt;T&gt;")]
    [TestCase("InvalidValueException{int}")]
    public async Task TestIgnoresGenericType(string exceptionType)
    {
        string Source = $$"""
            using System;

            namespace Sample;

            public class InvalidValueException<T> : ArgumentException
            {
            }

            public static class Checks
            {
                /// <precondition condition="x is not null" exception="{{exceptionType}}">x must not be null.</precondition>
                public static void Check<T>(T x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }
}
