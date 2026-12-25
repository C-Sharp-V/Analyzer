extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;

[TestFixture]
internal sealed class InvariantGuardedStateTests
{
    private const string Id = "CSV2015";
    private const string Condition = "Count >= 0";
    private const string PropertyMember = "property 'Count'";
    private const string PublicClass = "public class Counter";

    // Only the state that no other assembly can write is accepted.
    [TestCase(PublicClass, "public int Count { get; private set; }", PropertyMember, false)]
    [TestCase(PublicClass, "protected int Count { get; private set; }", PropertyMember, false)]
    [TestCase(PublicClass, "public int Count { get; private protected set; }", PropertyMember, false)]
    [TestCase(PublicClass, "public int Count { get; internal set; }", PropertyMember, false)]
    [TestCase(PublicClass, "public int Count { get; protected set; }", PropertyMember, true)]
    [TestCase(PublicClass, "public int Count { get; protected internal set; }", PropertyMember, true)]
    [TestCase(PublicClass, "public int Count { get; set; }", PropertyMember, true)]
    [TestCase(PublicClass, "private int Count;", "field 'Count'", false)]
    [TestCase(PublicClass, "internal int Count;", "field 'Count'", false)]
    [TestCase(PublicClass, "protected int Count;", "field 'Count'", true)]
    [TestCase(PublicClass, "public int Count;", "field 'Count'", true)]
    [TestCase(PublicClass, "private static int Count;", "field 'Count'", true)]
    [TestCase(PublicClass, "public static int Count { get; private set; }", PropertyMember, true)]
    [TestCase("internal class Counter", "public int Count { get; set; }", PropertyMember, false)]
    [TestCase("internal class Counter", "public int Count { get; protected set; }", PropertyMember, false)]
    [TestCase("public sealed class Counter", "protected int Count;", "field 'Count'", false)]
    [TestCase("public struct Counter", "public int Count { get; private set; }", PropertyMember, true)]
    [TestCase("public struct Counter", "private int Count;", "field 'Count'", true)]
    [TestCase("public record Counter", "public int Count { get; private set; }", PropertyMember, false)]
    public async Task TestChecksAccessibility(string type, string member, string reportedMember, bool isReported)
        => await VerifyMembersAsync(type, member, reportedMember, isReported).ConfigureAwait(false);

    // Other assemblies can derive from a class only if it has a constructor that they can call.
    [TestCase("private Counter() { }", false)]
    [TestCase("internal Counter() { }", false)]
    [TestCase("private protected Counter() { }", false)]
    [TestCase("protected Counter() { }", true)]
    [TestCase("public Counter() { }", true)]
    [TestCase("private Counter() { } protected Counter(int count) { Count = count; }", true)]
    public async Task TestChecksConstructors(string constructor, bool isReported)
        => await VerifyMembersAsync(PublicClass, $"{constructor} public int Count {{ get; protected set; }}", PropertyMember, isReported).ConfigureAwait(false);

    // A class of the assembly gives the protected members of its base class to the classes derived from it in other assemblies.
    [TestCase("public class Open : Counter { }", true)]
    [TestCase("public class Middle : Counter { internal Middle() { } } public class Open : Middle { }", true)]
    [TestCase("public sealed class Closed : Counter { }", false)]
    [TestCase("internal class Closed : Counter { }", false)]
    [TestCase("public class Outer { public class Open : Counter { } }", true)]
    [TestCase("public class Other { }", false)]
    public async Task TestChecksDerivedClasses(string otherTypes, bool isReported)
        => await VerifyMembersAsync(PublicClass, "internal Counter() { } public int Count { get; protected set; }", PropertyMember, isReported, otherTypes: otherTypes).ConfigureAwait(false);

    // The property is written through the interface, from any assembly.
    [TestCase("internal class Counter : ICounter", "", true)]
    [TestCase("internal class Counter", "internal class Derived : Counter, ICounter { }", true)]
    [TestCase("internal class Counter : IReadCounter", "", false)]
    public async Task TestChecksInterfaces(string type, string otherTypes, bool isReported)
    {
        string InterfaceTypes = $"public interface ICounter {{ int Count {{ get; set; }} }} public interface IReadCounter {{ int Count {{ get; }} }} {otherTypes}";
        await VerifyMembersAsync(type, "public int Count { get; set; }", PropertyMember, isReported, otherTypes: InterfaceTypes).ConfigureAwait(false);
    }

    // The code of a test assembly, recognized by its name, is trusted to keep the invariant.
    [TestCase("Sample.Test", "internal", false)]
    [TestCase("Sample.Tests", "internal", false)]
    [TestCase("Sample.UnitTests", "internal", false)]
    [TestCase("Sample.IntegrationTests", "internal", false)]
    [TestCase("sample.test", "internal", false)]
    [TestCase("Sample.Test, PublicKey=0024", "internal", false)]
    [TestCase("Sample.Product", "internal", true)]
    [TestCase("SampleTest", "internal", true)]
    [TestCase("Sample.Test.Product", "internal", true)]
    [TestCase("Sample.Product", "private protected", true)]
    [TestCase("Sample.Product", "private", false)]
    public async Task TestChecksFriendAssemblies(string friend, string accessibility, bool isReported)
        => await VerifyMembersAsync(PublicClass, $"public int Count {{ get; {accessibility} set; }}", PropertyMember, isReported, assemblyAttributes: $"""[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("{friend}")]""").ConfigureAwait(false);

    [Test]
    public async Task TestReportsWhenOneFriendIsNotTestAssembly()
    {
        const string Attributes = """
            [assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Sample.Test")]
            [assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Sample.Product")]
            """;

        await VerifyMembersAsync(PublicClass, "public int Count { get; internal set; }", PropertyMember, isReported: true, assemblyAttributes: Attributes).ConfigureAwait(false);
    }

    // The members of a base class that change its state don't keep the invariant of a derived class.
    [TestCase("internal int Count { get; set; }", "")]
    [TestCase("internal int Count { get; private protected set; }", "")]
    [TestCase("private int Value; public int Total => Value;", "public int Count => Total;")]
    public async Task TestReportsStateOfBaseClass(string baseMember, string member)
        => await VerifyMembersAsync("public class Counter : Root", member, PropertyMember, isReported: true, otherTypes: $"public class Root {{ {baseMember} }}").ConfigureAwait(false);

    // A getter or a method is accepted if its body reads only accepted state.
    [TestCase("private int Value; public int Count => Value;", PropertyMember, false)]
    [TestCase("private int Value; public int Count { get => Value; }", PropertyMember, false)]
    [TestCase("private int Value; public int Count { get { return Value; } }", PropertyMember, false)]
    [TestCase("private int Value; public int Count { get => Value; set => Value = value; }", PropertyMember, false)]
    [TestCase("private int Value; private int Half => Value / 2; public int Count => Half;", PropertyMember, false)]
    [TestCase("private int Value; public int Count { get { int x = Value; return x; } }", PropertyMember, true)]
    [TestCase("public int Value; public int Count => Value;", PropertyMember, true)]
    [TestCase("public int Value; private int Half => Value / 2; public int Count => Half;", PropertyMember, true)]
    [TestCase("private int Value; public int Count => Value++;", PropertyMember, true)]
    [TestCase("private int Value; public virtual int Count => Value;", PropertyMember, true)]
    [TestCase("private int Value; public int Count => Value == 0 ? 0 : Count;", PropertyMember, false)]
    [TestCase("public virtual int Count { get; private set; }", PropertyMember, true)]
    [TestCase("public int Count { get; private set => field = value; }", PropertyMember, true)]
    public async Task TestChecksGetterBody(string members, string reportedMember, bool isReported)
        => await VerifyMembersAsync(PublicClass, members, reportedMember, isReported).ConfigureAwait(false);

    [TestCase("private int Value; public int GetCount() => Value;", false)]
    [TestCase("private int Value; public int GetCount() { return Value; }", false)]
    [TestCase("public int Value; public int GetCount() => Value;", true)]
    [TestCase("private int Value; public int GetCount() { int x = Value; return x; }", true)]
    [TestCase("private int Value; public virtual int GetCount() => Value;", true)]
    [TestCase("private int Value; public int GetCount() => Next(1); private int Next(int n) => n <= 0 ? Value : GetCount();", false)]
    public async Task TestChecksMethodBody(string members, bool isReported)
        => await VerifyAsync(PublicClass, members, "GetCount() >= 0", "method 'GetCount'", isReported, string.Empty, string.Empty).ConfigureAwait(false);

    [TestCase("private int Value;", false)]
    [TestCase("public int Value;", true)]
    public async Task TestFollowsPartialMethod(string field, bool isReported)
        => await VerifyAsync("public partial class Counter", $"{field} public partial int GetCount(); public partial int GetCount() => Value;", "GetCount() >= 0", "method 'GetCount'", isReported, string.Empty, string.Empty).ConfigureAwait(false);

    // The translation of a member that implements an interface can read any state.
    [Test]
    public async Task TestReportsGetterThatImplementsInterface()
        => await VerifyMembersAsync("public class Counter : ICounter", "private int Value; public int Count => Value;", PropertyMember, isReported: true, otherTypes: "public interface ICounter { int Count { get; } }").ConfigureAwait(false);

    [Test]
    public async Task TestReportsMethodThatImplementsInterface()
        => await VerifyAsync("public class Counter : ICounter", "private int Value; public int GetCount() => Value;", "GetCount() >= 0", "method 'GetCount'", isReported: true, "public interface ICounter { int GetCount(); }", string.Empty).ConfigureAwait(false);

    // C# allows a parameter of a primary constructor to be assigned.
    [Test]
    public async Task TestReportsGetterThatReadsPrimaryConstructorParameter()
        => await VerifyMembersAsync("public class Counter(int value)", "public int Count => value;", PropertyMember, isReported: true).ConfigureAwait(false);

    // The getter is in another file, which has its own semantic model.
    [Test]
    public async Task TestFollowsGetterInOtherFile()
    {
        const string Source = $$"""
            namespace Sample;

            /// <invariant condition="{{Condition}}">The count is not negative.</invariant>
            public partial class Counter
            {
                private int Value;
            }
            """;
        const string OtherSource = """
            namespace Sample;

            public partial class Counter
            {
                public int Count => Value;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, OtherSource, isCSharpV: true).ConfigureAwait(false);
    }

    private static async Task VerifyMembersAsync(string type, string members, string reportedMember, bool isReported, string otherTypes = "", string assemblyAttributes = "")
        => await VerifyAsync(type, members, Condition, reportedMember, isReported, otherTypes, assemblyAttributes).ConfigureAwait(false);

    private static async Task VerifyAsync(string type, string members, string condition, string reportedMember, bool isReported, string otherTypes, string assemblyAttributes)
    {
        string Attribute = isReported ? $"{{|#0:condition=\"{condition}\"|}}" : $"condition=\"{condition}\"";
        string Source = $$"""
            {{assemblyAttributes}}

            namespace Sample;

            /// <invariant {{Attribute}}>The count is not negative.</invariant>
            {{type}}
            {
                {{members}}
            }

            {{otherTypes}}
            """;

        if (isReported)
        {
            await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
                Source,
                isCSharpV: true,
                AnalyzerVerifier.Diagnostic(Id, 0, $"Invariant '{condition}' reads {reportedMember}, which can change after construction")).ConfigureAwait(false);
        }
        else
        {
            await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
        }
    }
}
