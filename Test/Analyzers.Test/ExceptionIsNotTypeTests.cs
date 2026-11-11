extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class ExceptionIsNotTypeTests
{
    private const string Id = "CSV2002";

    [Test]
    public async Task TestReportsNamespace()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <precondition condition="x is not null" {|#0:cref="System"|}>x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition exception 'System' does not resolve to a type")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsMethod()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <precondition condition="x is not null" {|#0:cref="string.IsNullOrEmpty"|}>x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition exception 'string.IsNullOrEmpty' does not resolve to a type")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresUnknownType()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <precondition condition="x is not null" cref="SomeException">x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresInvalidTypeName()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <precondition condition="x is not null" cref="System..ArgumentException">x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    // A cref attribute without a value is badly formed XML (CS1570), and is parsed as a text attribute.
    [Test]
    public async Task TestIgnoresCrefWithoutValue()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <precondition condition="x is not null" cref>x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresTypeResolvedWithUsing()
    {
        const string Source = """
            using System;

            namespace Sample;

            public static class Checks
            {
                /// <precondition condition="x is not null" cref="ArgumentNullException">x must not be null.</precondition>
                public static void Check(string x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("InvalidValueException{T}")]
    [TestCase("InvalidValueException&lt;T&gt;", TestName = "{m}(EntitiesAroundTypeParameter)")]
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
                /// <precondition condition="x is not null" cref="{{exceptionType}}">x must not be null.</precondition>
                public static void Check<T>(T x)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }
}
