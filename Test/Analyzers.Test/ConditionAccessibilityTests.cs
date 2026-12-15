extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class ConditionAccessibilityTests
{
    private const string PreconditionId = "CSV2004";
    private const string PostconditionId = "CSV2006";

    // A client must be able to use the accessor that the condition reads, and to read an event, which only its type can do.
    [TestCase("public int Count { private get; set; }", "Count > 0")]
    [TestCase("public int Count { internal get; set; }", "this is { Count: > 0 }")]
    [TestCase("public int Count { protected get; set; }", "other.Count > 0")]
    [TestCase("public event System.Action Changed;", "Changed is not null")]
    [TestCase("internal bool IsValid() => true;", "IsValid()")]
    public async Task TestReportsMemberThatClientsCannotRead(string member, string condition)
        => await VerifyMemberAsync(member, condition, "public", isReported: true).ConfigureAwait(false);

    [TestCase("public int Count { private get; set; }", "Count > 0", "private")]
    [TestCase("public int Count { internal get; set; }", "Count > 0", "internal")]
    [TestCase("public int Count { get; private set; }", "Count > 0", "public")]
    [TestCase("public int Count { protected get; set; }", "Count > 0", "protected")]
    [TestCase("public int Count { private get; set; }", "nameof(Count).Length > 0", "public")]
    [TestCase("public event System.Action Changed;", "Changed is not null", "private")]
    [TestCase("public event System.Action Changed;", "nameof(Changed).Length > 0", "public")]
    [TestCase("protected int Count;", "Count > 0", "protected")]
    [TestCase("protected internal int Count;", "Count > 0", "protected internal")]
    [TestCase("protected internal int Count;", "Count > 0", "protected")]
    [TestCase("protected internal int Count;", "Count > 0", "internal")]
    [TestCase("private protected int Count;", "Count > 0", "private protected")]
    [TestCase("private protected int Count;", "Count > 0", "private")]
    [TestCase("protected int Count;", "Count > 0", "private protected")]
    [TestCase("internal int Count;", "Count > 0", "private protected")]
    public async Task TestIgnoresMemberThatClientsCanRead(string member, string condition, string accessibility)
        => await VerifyMemberAsync(member, condition, accessibility, isReported: false).ConfigureAwait(false);

    [TestCase("protected int Count;", "protected internal")]
    [TestCase("protected int Count;", "internal")]
    [TestCase("internal int Count;", "protected")]
    [TestCase("private protected int Count;", "protected")]
    [TestCase("private protected int Count;", "internal")]
    [TestCase("private int Count;", "private protected")]
    public async Task TestReportsMemberLessAccessible(string member, string accessibility)
        => await VerifyMemberAsync(member, "Count > 0", accessibility, isReported: true).ConfigureAwait(false);

    // An accessor of an overriding property can be inherited from the overridden property.
    [Test]
    public async Task TestReportsInheritedAccessorThatClientsCannotRead()
    {
        const string Condition = "Count > 0";
        const string Source = $$"""
            namespace Sample;

            public class Root
            {
                public virtual int Count { internal get; set; }
            }

            public class Reader : Root
            {
                public override int Count { set => base.Count = value; }

                /// <precondition {|#0:condition="{{Condition}}"|} cref="System.ArgumentException">The count is positive.</precondition>
                public void Read()
                {
                }
            }
            """;

        await VerifyAsync(Source, PreconditionId, $"Precondition '{Condition}' is not a valid condition", isReported: true).ConfigureAwait(false);
    }

    // A member of a nested type is accessible within the type, and its public members where the type is accessible.
    [TestCase("private", "private int Count;", "public", true)]
    [TestCase("private", "private int Count;", "private", false)]
    [TestCase("private", "internal int Count;", "public", false)]
    [TestCase("protected", "protected int Count;", "public", true)]
    [TestCase("protected", "public int Count;", "public", false)]
    [TestCase("public", "private int Count;", "internal", true)]
    public async Task TestChecksMemberOfNestedType(string typeAccessibility, string member, string accessibility, bool isReported)
    {
        const string Condition = "Count > 0";
        string Source = $$"""
            namespace Sample;

            public class Outer
            {
                {{typeAccessibility}} class Inner
                {
                    {{member}}

                    /// <precondition {{CreateAttribute(Condition, isReported)}} cref="System.ArgumentException">The count is positive.</precondition>
                    {{accessibility}} void Use()
                    {
                    }
                }
            }
            """;

        await VerifyAsync(Source, PreconditionId, $"Precondition '{Condition}' is not a valid condition", isReported).ConfigureAwait(false);
    }

    // A private member of a nested type is used only where the members of the outer type are accessible.
    [TestCase("private static int Count;", "private", false)]
    [TestCase("protected static int Count;", "private", false)]
    [TestCase("protected static int Count;", "protected", true)]
    public async Task TestChecksMemberOfOuterType(string member, string accessibility, bool isReported)
    {
        const string Condition = "Count > 0";
        string Source = $$"""
            namespace Sample;

            public class Outer
            {
                {{member}}

                public class Inner
                {
                    /// <precondition {{CreateAttribute(Condition, isReported)}} cref="System.ArgumentException">The count is positive.</precondition>
                    {{accessibility}} void Use()
                    {
                    }
                }
            }
            """;

        await VerifyAsync(Source, PreconditionId, $"Precondition '{Condition}' is not a valid condition", isReported).ConfigureAwait(false);
    }

    [TestCase("class", "protected")]
    [TestCase("class", "private")]
    [TestCase("interface", "protected")]
    [TestCase("interface", "private")]
    public async Task TestIgnoresInheritedProtectedMember(string kind, string accessibility)
    {
        string Source = $$"""
            namespace Sample;

            public {{kind}} Root
            {
                protected static int Count => 1;
            }

            public {{kind}} Derived : Root
            {
                /// <precondition condition="Root.Count > 0" cref="System.ArgumentException">The count is positive.</precondition>
                {{accessibility}} static void Use()
                {
                }
            }
            """;

        await VerifyAsync(Source, PreconditionId, string.Empty, isReported: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsFileLocalType()
    {
        const string Condition = "FileOnly.Count > 0";
        const string Source = $$"""
            namespace Sample;

            file static class FileOnly
            {
                public static int Count => 1;

                /// <precondition condition="{{Condition}}" cref="System.ArgumentException">The count is positive.</precondition>
                public static void Use()
                {
                }
            }

            internal class Reader
            {
                /// <precondition {|#0:condition="{{Condition}}"|} cref="System.ArgumentException">The count is positive.</precondition>
                internal void Read()
                {
                }

                /// <precondition condition="{{Condition}}" cref="System.ArgumentException">The count is positive.</precondition>
                private void Check()
                {
                }
            }
            """;

        await VerifyAsync(Source, PreconditionId, $"Precondition '{Condition}' is not a valid condition", isReported: true).ConfigureAwait(false);
    }

    // The private members of a partial type can be used in all its files.
    [Test]
    public async Task TestReportsFileLocalTypeInPartialType()
    {
        const string Condition = "FileOnly.Count > 0";
        const string Source = $$"""
            namespace Sample;

            file static class FileOnly
            {
                public static int Count => 1;
            }

            internal partial class Reader
            {
                /// <precondition {|#0:condition="{{Condition}}"|} cref="System.ArgumentException">The count is positive.</precondition>
                private void Check()
                {
                }
            }
            """;
        const string OtherSource = """
            namespace Sample;

            internal partial class Reader
            {
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            OtherSource,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(PreconditionId, 0, $"Precondition '{Condition}' is not a valid condition")).ConfigureAwait(false);
    }

    [TestCase("public", true)]
    [TestCase("internal", false)]
    public async Task TestChecksMethodCalledByQuery(string accessibility, bool isReported)
    {
        const string Condition = "(from item in items where item > 0 select item) is not null";
        string Source = $$"""
            namespace Sample;

            public class Items
            {
            }

            public static class Query
            {
                internal static Items Where(this Items items, System.Func<int, bool> predicate) => items;

                /// <precondition {{CreateAttribute(Condition, isReported)}} cref="System.ArgumentException">Some items are positive.</precondition>
                {{accessibility}} static void Use(Items items)
                {
                }
            }
            """;

        await VerifyAsync(Source, PreconditionId, $"Precondition '{Condition}' is not a valid condition", isReported).ConfigureAwait(false);
    }

    // The parameter of a primary constructor is a private state of the type, except in the contract of the constructor.
    [TestCase("public", "size > 0", true)]
    [TestCase("internal", "size > 0", true)]
    [TestCase("public", "nameof(size).Length > 0", true)]
    [TestCase("private", "size > 0", false)]
    public async Task TestChecksPrimaryConstructorParameter(string accessibility, string condition, bool isReported)
    {
        string Source = $$"""
            namespace Sample;

            /// <precondition condition="{{condition}}" cref="System.ArgumentException">The size is valid.</precondition>
            public class Box(int size)
            {
                /// <precondition {{CreateAttribute(condition, isReported)}} cref="System.ArgumentException">The size is valid.</precondition>
                {{accessibility}} void Fill() => size++;
            }
            """;

        await VerifyAsync(Source, PreconditionId, $"Precondition '{condition}' is not a valid condition", isReported).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPrimaryConstructorParameterInAccessor()
    {
        const string Condition = "result == size";
        const string Source = $$"""
            namespace Sample;

            public class Box(int size)
            {
                /// <postcondition {|#0:condition="{{Condition}}"|}>The size is returned.</postcondition>
                public int Size => size;
            }
            """;

        await VerifyAsync(Source, PostconditionId, $"Postcondition '{Condition}' is not a valid condition", isReported: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresPositionalPropertyOfRecord()
    {
        const string Source = """
            namespace Sample;

            public record Box(int Size)
            {
                /// <precondition condition="Size > 0" cref="System.ArgumentException">The size is valid.</precondition>
                public void Fill()
                {
                }
            }
            """;

        await VerifyAsync(Source, PreconditionId, string.Empty, isReported: false).ConfigureAwait(false);
    }

    // An explicit implementation has the accessibility of the member it implements, restricted by that of its type.
    [TestCase("public", "public", "private int Count;", true)]
    [TestCase("public", "public", "internal int Count;", true)]
    [TestCase("public", "public", "public int Count;", false)]
    [TestCase("internal", "public", "internal int Count;", false)]
    [TestCase("internal", "public", "private int Count;", true)]
    [TestCase("public", "internal", "internal int Count;", false)]
    public async Task TestChecksExplicitImplementation(string interfaceAccessibility, string typeAccessibility, string member, bool isReported)
    {
        const string Condition = "Count > 0";
        string Source = $$"""
            namespace Sample;

            {{interfaceAccessibility}} interface IStore
            {
                void Add();
            }

            {{typeAccessibility}} class Store : IStore
            {
                {{member}}

                /// <precondition {{CreateAttribute(Condition, isReported)}} cref="System.ArgumentException">The count is positive.</precondition>
                void IStore.Add()
                {
                }
            }
            """;

        await VerifyAsync(Source, PreconditionId, $"Precondition '{Condition}' is not a valid condition", isReported).ConfigureAwait(false);
    }

    [TestCase("int IStore.Size")]
    [TestCase("int IStore.this[int index]")]
    public async Task TestReportsPrivateMemberInExplicitAccessor(string declaration)
    {
        const string Condition = "result == Count";
        string Source = $$"""
            namespace Sample;

            public interface IStore
            {
                int Size { get; }

                int this[int index] { get; }
            }

            public class Store : IStore
            {
                private int Count;

                /// <postcondition {|#0:condition="{{Condition}}"|}>The count is returned.</postcondition>
                {{declaration}} => Count;

                public int Size => Count;

                public int this[int index] => Count;
            }
            """;

        await VerifyAsync(Source, PostconditionId, $"Postcondition '{Condition}' is not a valid condition", isReported: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPrivateExceptionTypeInExplicitImplementation()
    {
        const string Source = """
            namespace Sample;

            public interface IStore
            {
                void Add(int count);
            }

            public class Store : IStore
            {
                private class FullException : System.ArgumentException
                {
                }

                /// <precondition condition="count > 0" {|#0:cref="FullException"|}>The count is positive.</precondition>
                void IStore.Add(int count)
                {
                }
            }
            """;

        await VerifyAsync(Source, "CSV2003", "Precondition exception type 'FullException' is less accessible than method 'Add'", isReported: true).ConfigureAwait(false);
    }

    // The private members of a static class can be used in all its extension blocks.
    [Test]
    public async Task TestIgnoresPrivateMemberInExtensionBlock()
    {
        const string Source = """
            namespace Sample;

            public static class Extensions
            {
                extension(int value)
                {
                    private int Twice => 2 * value;
                }

                extension(string text)
                {
                    /// <precondition condition="text.Length.Twice > 0" cref="System.ArgumentException">The text is long enough.</precondition>
                    private void Check()
                    {
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, LanguageVersion.Preview, isCSharpV: true).ConfigureAwait(false);
    }

    // A protected type outside a type is invalid (CS1527), and Roslyn keeps its accessibility with no containing type, so its members have no access to the protected members of its base type.
    [Test]
    public async Task TestReportsProtectedMemberInProtectedTypeOutsideType()
    {
        const string Condition = "Root.Count > 0";
        const string Source = $$"""
            namespace Sample;

            public class Root
            {
                protected static int Count => 1;
            }

            protected class {|#1:Derived|} : Root
            {
                /// <precondition {|#0:condition="{{Condition}}"|} cref="System.ArgumentException">The count is positive.</precondition>
                public static void Use()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(PreconditionId, 0, $"Precondition '{Condition}' is not a valid condition"),
            DiagnosticResult.CompilerError("CS1527").WithLocation(1)).ConfigureAwait(false);
    }

    // A protected type outside a type is invalid (CS1527), and Roslyn keeps its accessibility with no containing type. No type derives from it, so a condition that uses one of its members is reported, even in one of its own protected methods.
    [Test]
    public async Task TestReportsMemberOfProtectedTypeOutsideType()
    {
        const string Condition = "Count > 0";
        const string Source = $$"""
            namespace Sample;

            protected class {|#1:Hidden|}
            {
                public static int Count => 1;

                /// <precondition {|#0:condition="{{Condition}}"|} cref="System.ArgumentException">The count is positive.</precondition>
                protected void Read()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(PreconditionId, 0, $"Precondition '{Condition}' is not a valid condition"),
            DiagnosticResult.CompilerError("CS1527").WithLocation(1)).ConfigureAwait(false);
    }

    private static async Task VerifyMemberAsync(string member, string condition, string accessibility, bool isReported)
    {
        string Source = $$"""
            namespace Sample;

            public class Reader
            {
                {{member}}

                /// <precondition {{CreateAttribute(condition, isReported)}} cref="System.ArgumentException">The reader is valid.</precondition>
                {{accessibility}} void Read(Reader other)
                {
                }
            }
            """;

        await VerifyAsync(Source, PreconditionId, $"Precondition '{condition}' is not a valid condition", isReported).ConfigureAwait(false);
    }

    private static string CreateAttribute(string condition, bool isReported)
        => isReported ? $"{{|#0:condition=\"{condition}\"|}}" : $"condition=\"{condition}\"";

    private static async Task VerifyAsync(string source, string id, string message, bool isReported)
    {
        if (isReported)
            await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(source, isCSharpV: true, AnalyzerVerifier.Diagnostic(id, 0, message)).ConfigureAwait(false);
        else
            await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(source, isCSharpV: true).ConfigureAwait(false);
    }
}
