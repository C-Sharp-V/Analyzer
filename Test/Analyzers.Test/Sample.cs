namespace CSharpV.Analyzers.Test;

using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;

internal static class Sample
{
    public static MetadataReference DataModelExtensions { get; } = MetadataReference.CreateFromFile(Path.Combine(AppContext.BaseDirectory, "References", "CSharpV.DataModelExtensions.dll"));

    public static T CreateNull<T>()
        where T : class
        => null!;

    public static async Task<MetadataReference> CompileAsync(string assemblyName, string source)
    {
        ImmutableArray<MetadataReference> ReferenceList = await ReferenceAssemblies.Net.Net80.ResolveAsync(LanguageNames.CSharp, CancellationToken.None).ConfigureAwait(false);
        CSharpCompilation Compilation = CSharpCompilation.Create(assemblyName,
                                                                 [CSharpSyntaxTree.ParseText(source)],
                                                                 ReferenceList,
                                                                 new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using MemoryStream Stream = new();
        EmitResult Result = Compilation.Emit(Stream);

        Assert.That(Result.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error), Is.Empty);
        return MetadataReference.CreateFromImage(Stream.ToArray());
    }

    public static Task<MetadataReference> CompileFakeAsync()
    {
        // The test assembly of the contract catalog, whose contracts are in its Contracts/fake0123456789 directory.
        // Fake0123456789.MissingException, the exception of the precondition of Throwing.Run, is not declared on purpose.
        // ITwo.Reset is a static method that no type can implement, met first when looking for the interface member a method implements.
        // The properties of the Holder types are declared with both accessors, whatever their contract.
        const string FakeSource = """
            [assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

            namespace Fake0123456789;

            public static class Target
            {
                public static void Run() { }
            }

            public static class Inheriting
            {
                public static void Run() { }
            }

            public static class Cycle
            {
                public static void First() { }

                public static void Second() { }
            }

            public static class Throwing
            {
                public static void Run(int value) { }
            }

            public interface ITwo
            {
                static void Reset() { }

                void First();

                void Second();
            }

            public sealed class Implementer : ITwo
            {
                public void First() { }

                public void Second() { }

                public void Other() { }
            }

            public sealed class Holder
            {
                public int Value { get; set; }

                public int ReadOnly { get; set; }

                public int this[int index] { get => index; set { } }
            }

            public sealed class HolderInheriting
            {
                public int Value { get; set; }

                public int Run { get; set; }
            }

            public sealed class HolderCycle
            {
                public int First { get; set; }

                public int Second { get; set; }
            }

            public interface IHolder
            {
                int Count { get; set; }

                int Value { get; set; }
            }

            public sealed class HolderImplementer : IHolder
            {
                public int Count { get; set; }

                public int Value { get; set; }

                public int Other { get; set; }
            }

            public class HolderBase
            {
                public virtual int Value { get; set; }
            }

            public sealed class HolderDerived : HolderBase
            {
                public override int Value { get; set; }
            }

            public class MethodBase
            {
                public virtual void Run() { }
            }

            public sealed class MethodDerived : MethodBase
            {
                public override void Run() { }
            }

            public class BothBase
            {
                public virtual void Run() { }
            }

            public interface IBoth
            {
                void Run();
            }

            public sealed class Both : BothBase, IBoth
            {
                public override void Run() { }
            }

            public class HolderBothBase
            {
                public virtual int Value { get; set; }
            }

            public interface IHolderBoth
            {
                int Value { get; set; }
            }

            public sealed class HolderBoth : HolderBothBase, IHolderBoth
            {
                public override int Value { get; set; }
            }

            public sealed class Completed
            {
                public int Run(string value) => value.Length;

                public int Value { get; set; }
            }

            public sealed class Completing
            {
                public int AddException(string value) => value.Length;

                public int RemoveExceptions(string value) => value.Length;

                public int ReplacePreconditions(string value) => value.Length;

                public int RemovePreconditions(string value) => value.Length;

                public int AddPostcondition(string value) => value.Length;

                public int Value { get; set; }
            }

            public static class Extensions
            {
                public static int Measure(this string value) => value.Length;
            }

            public struct Counter
            {
                public static Counter operator ++(Counter value) => value;
            }

            public delegate void Handler();
            """;

        return CompileAsync("fake0123456789", FakeSource);
    }

    public static Task<MetadataReference> CompileSecondFakeAsync()
    {
        // The second version of the test assembly of the contract catalog, whose only contract is in its Contracts/fake0123456789/2.0.0.0 directory.
        const string FakeSource = """
            [assembly: System.Reflection.AssemblyVersion("2.0.0.0")]

            namespace Fake0123456789;

            public static class Versioned
            {
                public static void Run() { }
            }
            """;

        return CompileAsync("fake0123456789", FakeSource);
    }
}
