extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class InvariantMutableStateTests
{
    private const string Id = "CSV2015";

    [Test]
    public async Task TestReportsSettableProperty()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="Count >= 0"|}>The count is not negative.</invariant>
            public class Counter
            {
                /// <summary>Gets or sets the number of items counted.</summary>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'Count >= 0' reads property 'Count', which can change after construction")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsFieldThatIsNotReadonly()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="Name.Length > 0"|}>The name is not empty.</invariant>
            public class Person(string name)
            {
                private string Name = name;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'Name.Length > 0' reads field 'Name', which can change after construction")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPropertyWithGetterBody()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="Total >= 0"|}>The total is not negative.</invariant>
            public class Counter
            {
                private readonly int Count = 1;

                /// <summary>Gets the total.</summary>
                public int Total => Count * 2;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'Total >= 0' reads property 'Total', which can change after construction")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsInstanceMethod()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="IsValid()"|}>The counter is valid.</invariant>
            public class Counter
            {
                /// <summary>Checks the counter.</summary>
                /// <returns><see langword="true"/> if the counter is valid.</returns>
                public bool IsValid() => true;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'IsValid()' reads method 'IsValid', which can change after construction")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsIndexer()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="this[0] >= 0"|}>The first item is not negative.</invariant>
            public class Items
            {
                /// <summary>Gets an item.</summary>
                /// <param name="index">The index of the item.</param>
                public int this[int index] => index;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'this[0] >= 0' reads indexer 'this', which can change after construction")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPrimaryConstructorParameter()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="name.Length > 0"|}>The name is not empty.</invariant>
            public class Person(string name)
            {
                /// <summary>Gets the name of the person.</summary>
                /// <returns>The name.</returns>
                public string GetName() => name;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'name.Length > 0' reads parameter 'name', which can change after construction")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsStaticFieldThatIsNotReadonly()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="Limit > 0"|}>The limit is positive.</invariant>
            public class Counter
            {
                private static int Limit = 1;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'Limit > 0' reads field 'Limit', which can change after construction")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsInheritedSettableProperty()
    {
        const string Source = """
            namespace Sample;

            public class Counter
            {
                /// <summary>Gets or sets the number of items counted.</summary>
                public int Count { get; set; }
            }

            /// <invariant {|#0:condition="Count >= 0"|}>The count is not negative.</invariant>
            public class PositiveCounter : Counter
            {
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'Count >= 0' reads property 'Count', which can change after construction")).ConfigureAwait(false);
    }

    // A conversion of this is still an access through this.
    [Test]
    public async Task TestReportsPropertyThroughConvertedThis()
    {
        const string Source = """
            namespace Sample;

            public class Counter
            {
                /// <summary>Gets or sets the number of items counted.</summary>
                public int Count { get; set; }
            }

            /// <invariant {|#0:condition="((Counter)this).Count >= 0"|}>The count is not negative.</invariant>
            public class PositiveCounter : Counter
            {
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant '((Counter)this).Count >= 0' reads property 'Count', which can change after construction")).ConfigureAwait(false);
    }

    // The positional properties of a record structure that is not readonly have a set accessor.
    [Test]
    public async Task TestReportsPositionalPropertyOfMutableRecordStruct()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="Count >= 0"|}>The count is not negative.</invariant>
            public record struct Range(int Count);
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'Count >= 0' reads property 'Count', which can change after construction")).ConfigureAwait(false);
    }

    // The Deconstruct method of a record reads all its positional properties, and one of them can change.
    [Test]
    public async Task TestReportsDeconstructOfRecordWithSettablePositionalProperty()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="this is (>= 0, >= 0)"|}>The range is not negative.</invariant>
            public sealed record Range(int Start, int End)
            {
                public int End { get; set; } = End;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'this is (>= 0, >= 0)' reads method 'Deconstruct', which can change after construction")).ConfigureAwait(false);
    }

    // A property of a referenced assembly has no source, and its get accessor may have a body.
    [Test]
    public async Task TestReportsPropertyWithoutSource()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="Message.Length > 0"|}>The message is not empty.</invariant>
            public class ReadException : System.Exception
            {
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'Message.Length > 0' reads property 'Message', which can change after construction")).ConfigureAwait(false);
    }

    // A get-only property that cannot be overridden is checked for its source, which a property of a referenced assembly does not have.
    [Test]
    public async Task TestReportsNonVirtualPropertyWithoutSource()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="InnerException is null"|}>The exception has no inner exception.</invariant>
            public class ReadException : System.Exception
            {
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'InnerException is null' reads property 'InnerException', which can change after construction")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPropertyWithGetterBlock()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="Total >= 0"|}>The total is not negative.</invariant>
            public class Counter
            {
                private readonly int Count = 1;

                /// <summary>Gets the total.</summary>
                public int Total
                {
                    get { return Count * 2; }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'Total >= 0' reads property 'Total', which can change after construction")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsEvent()
    {
        const string Source = """
            using System;

            namespace Sample;

            /// <invariant {|#0:condition="Changed is not null"|}>The event has a handler.</invariant>
            public class Counter
            {
                /// <summary>Occurs when the counter changes.</summary>
                public event EventHandler? Changed;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'Changed is not null' reads event 'Changed', which can change after construction")).ConfigureAwait(false);
    }

    // Only the first member that can change is reported.
    [Test]
    public async Task TestReportsFirstMutableMemberOnly()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="Count >= 0 &amp;&amp; Total >= Count"|}>The counts are consistent.</invariant>
            public class Counter
            {
                /// <summary>Gets or sets the number of items counted.</summary>
                public int Count { get; set; }

                /// <summary>Gets or sets the total.</summary>
                public int Total { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, "Invariant 'Count >= 0 && Total >= Count' reads property 'Count', which can change after construction")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestAcceptsImmutableMembers()
    {
        const string Source = """
            namespace Sample;

            /// <invariant condition="Count >= 0 &amp;&amp; Name.Length > 0 &amp;&amp; Version > 0 &amp;&amp; Capacity >= Count &amp;&amp; Maximum > 0">The members are consistent.</invariant>
            public class Counter
            {
                private const int Maximum = 100;
                private static readonly int Version = 1;
                private readonly int Capacity = 10;

                /// <summary>Gets the number of items counted.</summary>
                public int Count { get; }

                /// <summary>Gets the name of the counter.</summary>
                public string Name { get; init; } = "Counter";
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestAcceptsRecordPositionalProperties()
    {
        const string Source = """
            namespace Sample;

            /// <invariant condition="Name.Length > 0 &amp;&amp; Version >= 0">The contract is valid.</invariant>
            public record Contract(string Name, int Version);

            /// <invariant condition="Start &lt;= End">The range is ordered.</invariant>
            public readonly record struct Range(int Start, int End);
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    // The pattern of the data model: an init accessor that normalizes its value, whose get accessor has no body.
    [Test]
    public async Task TestAcceptsNormalizingInitAccessor()
    {
        const string Source = """
            using System.Collections.Immutable;

            namespace Sample;

            /// <invariant condition="!Namespaces.IsDefault">The list of namespaces is never the default value.</invariant>
            public record AssemblyContract(string Name, ImmutableArray<string> Namespaces)
            {
                /// <summary>Gets the namespaces.</summary>
                public ImmutableArray<string> Namespaces { get; init => field = value.IsDefault ? [] : value; } = Namespaces.IsDefault ? [] : Namespaces;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    // The members of other values are left to the translation to Dafny, as well as static methods.
    [Test]
    public async Task TestAcceptsMembersOfOtherValuesAndStaticMethods()
    {
        const string Source = """
            using System.Collections.Generic;

            namespace Sample;

            /// <invariant condition="Items.Count >= 0 &amp;&amp; !Items.Contains(-1) &amp;&amp; Settings.Limit > 0 &amp;&amp; !string.IsNullOrEmpty(Name) &amp;&amp; System.Array.TrueForAll(Values, p => p >= 0)">The items are valid.</invariant>
            public class Counter
            {
                private readonly List<int> Items = [];
                private readonly int[] Values = [];
                private readonly Options Settings = new();

                /// <summary>Gets the name of the counter.</summary>
                public string Name { get; } = "Counter";
            }

            public class Options
            {
                /// <summary>The maximum number of items.</summary>
                public int Limit = 10;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    // Without the C#V compiler, conditions are not checked.
    [Test]
    public async Task TestIgnoresMutableStateWithoutCSharpV()
    {
        const string Source = """
            namespace Sample;

            /// <invariant condition="Count >= 0">The count is not negative.</invariant>
            public class Counter
            {
                /// <summary>Gets or sets the number of items counted.</summary>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }
}
