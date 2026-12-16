extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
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
                /// <precondition condition="x is not null" {|#0:cref="Exception"|}>x must not be null.</precondition>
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

    // A regular comment between the documentation comment and the member does not hide the documentation.
    [Test]
    public async Task TestReportsTypeOfDocumentationBeforeComment()
    {
        const string Source = """
            using System;

            namespace Sample;

            public static class Checks
            {
                /// <precondition condition="x is not null" {|#0:cref="Exception"|}>x must not be null.</precondition>
                // The value is checked.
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

    // Without a core library that defines ArgumentException, the base type of the exception cannot be checked.
    [Test]
    public async Task TestIgnoresTypeWithoutArgumentException()
    {
        const string Source = """
            namespace System
            {
                public class Object
                {
                }

                public abstract class ValueType
                {
                }

                public struct Void
                {
                }

                public class Exception
                {
                }
            }

            namespace Sample
            {
                public class InvalidValueException : System.Exception
                {
                }

                public static class Checks
                {
                    /// <precondition condition="x is not null" cref="InvalidValueException">x must not be null.</precondition>
                    public static void Check(object x)
                    {
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, new ReferenceAssemblies("none"), isCSharpV: false).ConfigureAwait(false);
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
                /// <precondition condition="count >= 0" {|#0:cref="InvalidCountException"|}>The count must not be negative.</precondition>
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

    // A file-local type is not accessible in the other files of the assembly.
    [Test]
    public async Task TestReportsFileLocalType()
    {
        const string Source = """
            using System;

            namespace Sample;

            file class InvalidCountException : ArgumentException
            {
            }

            internal static class Records
            {
                /// <precondition condition="count >= 0" {|#0:cref="InvalidCountException"|}>The count must not be negative.</precondition>
                internal static void ReadRecords(int count)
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

                /// <precondition condition="count >= 0" {|#0:cref="InvalidCountException"|}>The count must not be negative.</precondition>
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
                /// <precondition condition="count >= 0" cref="System.ArgumentOutOfRangeException">The count must not be negative.</precondition>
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
                /// <precondition condition="count >= 0" cref="InvalidCountException">The count must not be negative.</precondition>
                public static void ReadRecords(int count)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresInternalTypeOnInternalMethodOfPrivateType()
    {
        const string Source = """
            using System;

            namespace Sample;

            internal class InvalidCountException : ArgumentException
            {
            }

            public class Records
            {
                private class Reader
                {
                    /// <precondition condition="count >= 0" cref="InvalidCountException">The count must not be negative.</precondition>
                    internal void ReadRecords(int count)
                    {
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestIgnoresInternalTypeOnInternalMethodOfPrivateProtectedType()
    {
        const string Source = """
            using System;

            namespace Sample;

            internal class InvalidCountException : ArgumentException
            {
            }

            public class Records
            {
                private protected class Reader
                {
                    /// <precondition condition="count >= 0" cref="InvalidCountException">The count must not be negative.</precondition>
                    internal void ReadRecords(int count)
                    {
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsPrivateTypeOnInternalMethodOfPrivateProtectedType()
    {
        const string Source = """
            using System;

            namespace Sample;

            public class Records
            {
                private class InvalidCountException : ArgumentException
                {
                }

                private protected class Reader
                {
                    /// <precondition condition="count >= 0" {|#0:cref="InvalidCountException"|}>The count must not be negative.</precondition>
                    internal void ReadRecords(int count)
                    {
                    }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition exception type 'InvalidCountException' is less accessible than method 'ReadRecords'")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsProtectedInternalTypeOnPublicMethod()
    {
        const string Source = """
            using System;

            namespace Sample;

            public class Records
            {
                protected internal class InvalidCountException : ArgumentException
                {
                }

                /// <precondition condition="count >= 0" {|#0:cref="InvalidCountException"|}>The count must not be negative.</precondition>
                public void ReadRecords(int count)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition exception type 'InvalidCountException' is less accessible than method 'ReadRecords'")).ConfigureAwait(false);
    }

    [TestCase("public Records(int count) { }", "constructor 'Records'")]
    [TestCase("public int Count { get; set; }", "getter of property 'Count'")]
    [TestCase("public int Count { private get; set; }", "setter of property 'Count'")]
    [TestCase("public int Count { set { } }", "setter of property 'Count'")]
    [TestCase("public int Count { private get; init; }", "init accessor of property 'Count'")]
    [TestCase("public int this[int index] { get => index; set { } }", "getter of indexer 'this[int]'")]
    public async Task TestReportsTypeLessAccessibleThanCodeMember(string member, string name)
    {
        string Source = $$"""
            using System;

            namespace Sample;

            internal class InvalidCountException : ArgumentException
            {
            }

            public class Records
            {
                /// <precondition condition="true" {|#0:cref="InvalidCountException"|}>The count must not be negative.</precondition>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, $"Precondition exception type 'InvalidCountException' is less accessible than {name}")).ConfigureAwait(false);
    }

    [TestCase("class")]
    [TestCase("record")]
    [TestCase("struct")]
    public async Task TestReportsTypeLessAccessibleThanPrimaryConstructor(string kind)
    {
        string Source = $$"""
            using System;

            namespace Sample;

            internal class InvalidCountException : ArgumentException
            {
            }

            /// <precondition condition="true" {|#0:cref="InvalidCountException"|}>The count must not be negative.</precondition>
            public {{kind}} Records(int Count);
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition exception type 'InvalidCountException' is less accessible than constructor 'Records'")).ConfigureAwait(false);
    }

    // The accessibility of an accessor is that of its own modifier, or else that of its property.
    [TestCase("public int Count { get; internal set; }", "set")]
    [TestCase("public int Count { internal get; set; }", "get")]
    [TestCase("internal int Count { get; set; }", "")]
    [TestCase("protected internal int this[int index] { get => index; private protected set { } }", "set")]
    public async Task TestIgnoresInternalTypeOnInternalAccessor(string member, string accessor)
    {
        string AccessorAttribute = accessor.Length > 0 ? $" accessor=\"{accessor}\"" : string.Empty;
        string Source = $$"""
            using System;

            namespace Sample;

            internal class InvalidCountException : ArgumentException
            {
            }

            public class Records
            {
                /// <precondition condition="true" cref="InvalidCountException"{{AccessorAttribute}}>The count must not be negative.</precondition>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsTypeNotDerivedFromArgumentExceptionOnAccessor()
    {
        const string Source = """
            namespace Sample;

            public class Records
            {
                /// <precondition condition="value >= 0" {|#0:cref="System.Exception"|} accessor="set">The count must not be negative.</precondition>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Precondition exception type 'System.Exception' does not derive from 'ArgumentException'")).ConfigureAwait(false);
    }
}
