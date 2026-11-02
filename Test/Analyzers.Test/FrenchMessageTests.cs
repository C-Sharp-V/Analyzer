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
            AnalyzerVerifier.Diagnostic("CSV1005", 0, "La méthode 'Read' est déclarée ne pas lever d'exception, mais peut lever l'exception 'IOException'")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestPreconditionOnConstructor()
    {
        const string Source = """
            namespace Sample;

            public class RecordList
            {
                /// <{|#0:precondition|} condition="count >= 0" cref="System.ArgumentOutOfRangeException">The count must not be negative.</precondition>
                public RecordList(int count)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ContractTagAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic("CSV2000", 0, "La balise 'precondition' n'est pas prise en charge sur le constructeur 'RecordList' mais uniquement sur les méthodes")).ConfigureAwait(false);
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
