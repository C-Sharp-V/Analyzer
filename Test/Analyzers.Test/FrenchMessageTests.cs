extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using NUnit.Framework;
using ContractTagAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagAnalyzer;
using DocumentationModeAnalyzer = Analyzers::CSharpV.Analyzers.DocumentationModeAnalyzer;
using NoThrowViolationAnalyzer = Analyzers::CSharpV.Analyzers.NoThrowViolationAnalyzer;
using ResultLocalAnalyzer = Analyzers::CSharpV.Analyzers.ResultLocalAnalyzer;
using UndocumentedExceptionAnalyzer = Analyzers::CSharpV.Analyzers.UndocumentedExceptionAnalyzer;

[TestFixture]
[SetUICulture("fr-FR")]
internal sealed class FrenchMessageTests
{
    [Test]
    public void TestTitleIsTranslated()
    {
        DiagnosticDescriptor Descriptor = new UndocumentedExceptionAnalyzer().SupportedDiagnostics.Single();

        Assert.That(Descriptor.Title.ToString(new CultureInfo("fr-FR")), Is.EqualTo("Une méthode peut lever une exception non documentée"));
    }

    [Test]
    public async Task TestUndocumentedExceptionInMethod()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <summary>Reads the content of a file.</summary>
                public static string Read(string path)
                {
                    if (!File.Exists(path))
                        {|#0:throw new IOException("The file does not exist.");|}

                    return File.ReadAllText(path);
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV1001", 0, "La méthode 'Read' peut lever l'exception 'IOException', qui n'est pas documentée")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestNoThrowViolation()
    {
        const string Source = """
            using System.IO;

            namespace Sample;

            public static class Files
            {
                /// <nothrow/>
                public static string Read(string path)
                {
                    if (!File.Exists(path))
                        {|#0:throw new IOException("The file does not exist.");|}

                    return File.ReadAllText(path);
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV1005", 0, "La méthode 'Read' a une balise 'nothrow', mais peut lever l'exception 'IOException'")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestNoThrowViolationInGetter()
    {
        const string Source = """
            namespace Sample;

            public class RecordList
            {
                /// <nothrow accessor="get"/>
                public int this[int index] => {|#0:throw new System.InvalidOperationException()|};
            }
            """;

        await AnalyzerVerifier.VerifyAsync<NoThrowViolationAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV1005", 0, "L'accesseur get de l'indexeur 'this[int]' a une balise 'nothrow', mais peut lever l'exception 'InvalidOperationException'")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestPreconditionOnStaticConstructor()
    {
        const string Source = """
            namespace Sample;

            public class RecordList
            {
                /// <{|#0:precondition|} condition="true" cref="System.ArgumentException">The arguments are valid.</precondition>
                static RecordList()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV2000", 0, "La balise 'precondition' n'est pas prise en charge sur le constructeur statique 'RecordList' mais uniquement sur les méthodes, les constructeurs, les propriétés et les indexeurs")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestLessAccessibleExceptionTypeInSetter()
    {
        const string Source = """
            namespace Sample;

            internal sealed class InvalidCountException : System.ArgumentException
            {
            }

            public class RecordList
            {
                /// <precondition condition="value >= 0" {|#0:cref="InvalidCountException"|} accessor="set">The count must not be negative.</precondition>
                public int Count { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV2003", 0, "Le type d'exception 'InvalidCountException' de la précondition est moins accessible que l'accesseur set de la propriété 'Count'")).ConfigureAwait(false);
    }

    [TestCase("public void Read() { }", "get", "L'attribut 'accessor' n'est pas valide sur la méthode 'Read' mais uniquement sur les propriétés et les indexeurs")]
    [TestCase("public int Count { get; set; }", "Get", "L'attribut 'accessor' a la valeur 'Get', qui n'est ni 'get' ni 'set'")]
    [TestCase("public int Count { set { } }", "get", "La propriété 'Count' n'a pas d'accesseur 'get'")]
    [TestCase("public int this[int index] => index;", "set", "L'indexeur 'this[int]' n'a pas d'accesseur 'set' ou 'init'")]
    public async Task TestInvalidAccessor(string member, string accessor, string expected)
    {
        string Source = $$"""
            namespace Sample;

            public class RecordList
            {
                /// <nothrow {|#0:accessor="{{accessor}}"|}/>
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV2011", 0, expected)).ConfigureAwait(false);
    }

    [Test]
    public async Task TestDuplicateNoThrowInInitAccessor()
    {
        const string Source = """
            namespace Sample;

            public class RecordList
            {
                /// <nothrow/>
                /// <{|#0:nothrow|} accessor="set"/>
                public int Count { get; init; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV2009", 0, "L'accesseur init de la propriété 'Count' a plus d'une balise 'nothrow'")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestNoThrowWithExceptionTagsInConstructor()
    {
        const string Source = """
            namespace Sample;

            public class RecordList
            {
                /// <exception cref="System.IO.IOException">The file cannot be read.</exception>
                /// <{|#0:nothrow|}/>
                public RecordList()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV2010", 0, "La balise 'nothrow' n'est pas valide dans le constructeur 'RecordList', qui documente des exceptions")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestMissingCondition()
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
            AnalyzerVerifier.Diagnostic("CSV2001", 0, "La précondition n'a pas l'attribut 'condition'")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestExceptionTypeLessAccessibleThanMethod()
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
            AnalyzerVerifier.Diagnostic("CSV2003", 0, "Le type d'exception 'InvalidCountException' de la précondition est moins accessible que la méthode 'ReadRecords'")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestDescriptionWithoutPeriod()
    {
        const string Source = """
            namespace Sample;

            public static class Checks
            {
                /// <{|#0:postcondition|} condition="true">The check always succeeds</postcondition>
                public static bool Check()
                {
                    return true;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV2007", 0, "La description de la postcondition devrait se terminer par un point")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestInvariantDescriptionWithoutPeriod()
    {
        const string Source = """
            namespace Sample;

            /// <{|#0:invariant|} condition="Count >= 0">The count is not negative</invariant>
            public class Reader
            {
                /// <summary>Gets the number of records read.</summary>
                public int Count { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV2007", 0, "La description de l'invariant devrait se terminer par un point")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestInvariantNotSupported()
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
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV2012", 0, "La balise 'invariant' n'est pas prise en charge sur la classe statique 'Settings' mais uniquement sur les classes et les structures")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestMalformedInvariant()
    {
        const string Source = """
            namespace Sample;

            /// <{|#0:invariant|}>The count is not negative.</invariant>
            public class Reader
            {
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV2013", 0, "L'invariant n'a pas l'attribut 'condition'")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestInvalidInvariantCondition()
    {
        const string Source = """
            namespace Sample;

            /// <invariant {|#0:condition="Count is whatever"|}>The count is valid.</invariant>
            public class Reader
            {
                /// <summary>Gets the number of records read.</summary>
                public int Count { get; }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic("CSV2014", 0, "L'invariant 'Count is whatever' n'est pas une condition valide")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestInvariantReadsMutableState()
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
            AnalyzerVerifier.Diagnostic("CSV2015", 0, "L'invariant 'name.Length > 0' lit le paramètre 'name', qui peut changer après la construction")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestMalformedNoThrow()
    {
        const string Source = """
            namespace Sample;

            public static class Numbers
            {
                /// <nothrow {|#0:reason="none"|}/>
                /// <{|#1:nothrow|}>The method does not throw.</nothrow>
                public static int Sum(int a, int b) => a + b;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV2008", 0, "La balise 'nothrow' a un attribut 'reason' inconnu"),
            AnalyzerVerifier.Diagnostic("CSV2008", 1, "La balise 'nothrow' doit être vide"),
            AnalyzerVerifier.Diagnostic("CSV2009", 1, "La méthode 'Sum' a plus d'une balise 'nothrow'")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestNoThrowWithExceptionTags()
    {
        const string Source = """
            namespace Sample;

            public static class Files
            {
                /// <exception cref="System.IO.IOException">The file cannot be read.</exception>
                /// <{|#0:nothrow|}/>
                public static string Read(string path) => path;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV2010", 0, "La balise 'nothrow' n'est pas valide dans la méthode 'Read', qui documente des exceptions")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestResultLocalNotReturned()
    {
        const string Source = """
            namespace Sample;

            public static class Calculator
            {
                public static int Compute(int x)
                {
                    int result = x * x;
                    {|#0:return x;|}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ResultLocalAnalyzer>(
            Source,
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic("CSV1003", 0, "La méthode 'Compute' déclare une variable locale 'result' mais retourne une autre expression")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestDocumentationFileRequired()
    {
        const string Source = """
            namespace Sample;

            public static class Calculator
            {
                public static int Square(int x) => x * x;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<DocumentationModeAnalyzer>(
            Source,
            isCSharpV: true,
            DocumentationMode.None,
            AnalyzerVerifier.DiagnosticWithoutLocation("CSV1004", "Le compilateur C#V ne vérifie les contrats que si 'GenerateDocumentationFile' vaut 'true'")).ConfigureAwait(false);
    }
}
