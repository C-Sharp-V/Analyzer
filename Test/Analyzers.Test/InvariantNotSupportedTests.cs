extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class InvariantNotSupportedTests
{
    private const string Id = "CSV2012";

    [Test]
    public async Task TestReportsInvariantOnMethod()
    {
        const string Source = """
            namespace Sample;

            public class Reader
            {
                /// <summary>Gets the number of records read.</summary>
                public int Count { get; }

                /// <{|#0:invariant|} condition="Count >= 0">The count is not negative.</invariant>
                public int Read() => Count;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'invariant' is not supported on method 'Read', only on classes and structures")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsInvariantOnProperty()
    {
        const string Source = """
            namespace Sample;

            public class Reader
            {
                /// <{|#0:invariant|} condition="Count >= 0">The count is not negative.</invariant>
                public int Count { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'invariant' is not supported on property 'Count', only on classes and structures")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsInvariantOnStaticClass()
    {
        const string Source = """
            namespace Sample;

            /// <{|#0:invariant|} condition="Limit > 0">The limit is positive.</invariant>
            public static class Settings
            {
                /// <summary>The maximum number of records.</summary>
                public const int Limit = 10;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'invariant' is not supported on static class 'Settings', only on classes and structures")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsInvariantOnInterface()
    {
        const string Source = """
            namespace Sample;

            /// <{|#0:invariant|} condition="Version > 0">The version is positive.</invariant>
            public interface IContract
            {
                /// <summary>Gets the version of the contract.</summary>
                int Version { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'invariant' is not supported on interface 'IContract', only on classes and structures")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsInvariantOnEnum()
    {
        const string Source = """
            namespace Sample;

            /// <{|#0:invariant|} condition="true">Always true.</invariant>
            public enum Color
            {
                Red,
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'invariant' is not supported on enum 'Color', only on classes and structures")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsInvariantOnField()
    {
        const string Source = """
            namespace Sample;

            public class Reader
            {
                /// <{|#0:invariant|} condition="true">Always true.</invariant>
                public readonly int Count;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'invariant' is not supported on field 'Count', only on classes and structures")).ConfigureAwait(false);
    }

    // When the tag is not supported, the other diagnostics of the tag, such as a malformed tag or a description without period, are not reported.
    [Test]
    public async Task TestReportsOnlyNotSupportedForMalformedTag()
    {
        const string Source = """
            namespace Sample;

            public class Reader
            {
                /// <{|#0:invariant|} cref="System.ArgumentException">No period</invariant>
                public int Read() => 0;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Tag 'invariant' is not supported on method 'Read', only on classes and structures")).ConfigureAwait(false);
    }

    [TestCase("public class Reader", TestName = "TestIgnoresInvariantOnClass")]
    [TestCase("public abstract class Reader", TestName = "TestIgnoresInvariantOnAbstractClass")]
    [TestCase("public sealed partial class Reader", TestName = "TestIgnoresInvariantOnPartialClass")]
    [TestCase("public struct Reader", TestName = "TestIgnoresInvariantOnStruct")]
    [TestCase("public readonly struct Reader", TestName = "TestIgnoresInvariantOnReadonlyStruct")]
    [TestCase("public record Reader", TestName = "TestIgnoresInvariantOnRecord")]
    [TestCase("public readonly record struct Reader", TestName = "TestIgnoresInvariantOnRecordStruct")]
    public async Task TestIgnoresInvariantOnType(string declaration)
    {
        string Source = $$"""
            namespace Sample;

            /// <invariant condition="Count >= 0">The count is not negative.</invariant>
            {{declaration}}
            {
                /// <summary>Gets the number of records read.</summary>
                public int Count { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }
}
