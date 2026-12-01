extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CSharpV.CodeFixes;
using NUnit.Framework;
using ContractTagOrderAnalyzer = Analyzers::CSharpV.Analyzers.ContractTagOrderAnalyzer;

[TestFixture]
internal sealed class ContractTagOrderTests
{
    private const string Id = "CSV2100";
    private const string PreconditionBeforePostcondition = "Tag 'precondition' should be placed before tag 'postcondition'";
    private const string Precondition = """<precondition condition="x > 0" cref="System.ArgumentException">A.</precondition>""";
    private const string Exception = """<exception cref="System.IO.IOException">B.</exception>""";
    private const string NoThrow = "<nothrow/>";
    private const string Postcondition = """<postcondition condition="result > 0">C.</postcondition>""";
    private const string MarkedPrecondition = """<{|#0:precondition|} condition="x > 0" cref="System.ArgumentException">A.</precondition>""";
    private const string MarkedException = """<{|#0:exception|} cref="System.IO.IOException">B.</exception>""";
    private const string MarkedNoThrow = "<{|#0:nothrow|}/>";
    private const string MarkedPostcondition = """<{|#0:postcondition|} condition="result > 0">C.</postcondition>""";

    [TestCase(Postcondition, MarkedPrecondition, "precondition", "postcondition")]
    [TestCase(Exception, MarkedPrecondition, "precondition", "exception")]
    [TestCase(NoThrow, MarkedPrecondition, "precondition", "nothrow")]
    [TestCase(Postcondition, MarkedException, "exception", "postcondition")]
    [TestCase(Postcondition, MarkedNoThrow, "nothrow", "postcondition")]
    public async Task TestReportsTagOutOfOrder(string first, string second, string name, string laterName)
        => await AnalyzerVerifier.VerifyEditorConfigAsync<ContractTagOrderAnalyzer>(
            CreateMethod(first, second),
            string.Empty,
            AnalyzerVerifier.InfoDiagnostic(Id, 0, $"Tag '{name}' should be placed before tag '{laterName}'")).ConfigureAwait(false);

    [TestCase(Precondition, Exception, Postcondition)]
    [TestCase(Precondition, NoThrow, Postcondition)]
    [TestCase(Precondition, Precondition, Postcondition)]
    [TestCase(Exception, NoThrow, Exception)]
    [TestCase(Precondition, "<returns>The result.</returns>", Postcondition)]
    [TestCase(Postcondition, "<returns>The result.</returns>", "<other/>")]
    [TestCase(Postcondition, "<x:precondition/>", "<remarks><precondition/></remarks>")]
    public async Task TestIgnoresTagsInOrder(string first, string second, string third)
        => await AnalyzerVerifier.VerifyEditorConfigAsync<ContractTagOrderAnalyzer>(CreateMethod(first, second, third), string.Empty).ConfigureAwait(false);

    [Test]
    public async Task TestIgnoresMemberWithoutTag()
        => await AnalyzerVerifier.VerifyEditorConfigAsync<ContractTagOrderAnalyzer>(CreateMethod(), string.Empty).ConfigureAwait(false);

    // The last tag is out of order too, but only the first one is reported, with the first of the tags it should precede.
    [Test]
    public async Task TestReportsOnceWithFirstLaterTag()
        => await AnalyzerVerifier.VerifyEditorConfigAsync<ContractTagOrderAnalyzer>(
            CreateMethod(Precondition, Exception, Postcondition, MarkedPrecondition, Exception),
            string.Empty,
            AnalyzerVerifier.InfoDiagnostic(Id, 0, "Tag 'precondition' should be placed before tag 'exception'")).ConfigureAwait(false);

    [TestCase("postcondition, exception, precondition")]
    [TestCase("POSTCONDITION,Exception,  Precondition  ")]
    [TestCase("postcondition, precondition, exception")]
    [TestCase("exception, postcondition, precondition")]
    public async Task TestIgnoresTagsInConfiguredOrder(string order)
        => await AnalyzerVerifier.VerifyEditorConfigAsync<ContractTagOrderAnalyzer>(CreateMethod(Postcondition, Precondition), CreateConfig(order)).ConfigureAwait(false);

    [TestCase("postcondition, exception, precondition")]
    [TestCase("exception, postcondition, precondition")]
    public async Task TestReportsTagOutOfConfiguredOrder(string order)
        => await AnalyzerVerifier.VerifyEditorConfigAsync<ContractTagOrderAnalyzer>(
            CreateMethod(Precondition, MarkedPostcondition),
            CreateConfig(order),
            AnalyzerVerifier.InfoDiagnostic(Id, 0, "Tag 'postcondition' should be placed before tag 'precondition'")).ConfigureAwait(false);

    [TestCase("")]
    [TestCase("postcondition")]
    [TestCase("postcondition, precondition")]
    [TestCase("postcondition, postcondition, precondition")]
    [TestCase("postcondition, exception, precondition, exception")]
    [TestCase("postcondition, exception, precondition,")]
    [TestCase("postcondition, nothrow, precondition")]
    [TestCase("2, 1, 0")]
    public async Task TestUsesDefaultOrderIfConfiguredOrderIsNotValid(string order)
        => await AnalyzerVerifier.VerifyEditorConfigAsync<ContractTagOrderAnalyzer>(
            CreateMethod(Postcondition, MarkedPrecondition),
            CreateConfig(order),
            AnalyzerVerifier.InfoDiagnostic(Id, 0, PreconditionBeforePostcondition)).ConfigureAwait(false);

    [TestCase("public int Field;")]
    [TestCase("public int Property { get; set; }")]
    [TestCase("static Records() { }")]
    [TestCase("public class Inner { }")]
    [TestCase("public enum Inner { }")]
    [TestCase("public delegate void Inner();")]
    [TestCase("public event System.Action? Changed;")]
    public async Task TestReportsTagOfAnyMember(string member)
    {
        string Source = $$"""
            namespace Sample;

            public class Records
            {
                /// {{Postcondition}}
                /// {{MarkedPrecondition}}
                {{member}}
            }
            """;

        await AnalyzerVerifier.VerifyEditorConfigAsync<ContractTagOrderAnalyzer>(Source, string.Empty, AnalyzerVerifier.InfoDiagnostic(Id, 0, PreconditionBeforePostcondition)).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsMalformedTag()
        => await AnalyzerVerifier.VerifyEditorConfigAsync<ContractTagOrderAnalyzer>(
            CreateMethod(Postcondition, "<{|#0:precondition|}/>"),
            string.Empty,
            AnalyzerVerifier.InfoDiagnostic(Id, 0, PreconditionBeforePostcondition)).ConfigureAwait(false);

    [Test]
    public async Task TestReportsEachComment()
    {
        const string Source = $$"""
            namespace Sample;

            /// {{Postcondition}}
            /// {{MarkedPrecondition}}
            public class Records
            {
                /// {{Precondition}}
                public int First;

                /// {{Postcondition}}
                /// <{|#1:exception|} cref="System.IO.IOException">B.</exception>
                public int Second;
            }
            """;

        await AnalyzerVerifier.VerifyEditorConfigAsync<ContractTagOrderAnalyzer>(
            Source,
            string.Empty,
            AnalyzerVerifier.InfoDiagnostic(Id, 0, PreconditionBeforePostcondition),
            AnalyzerVerifier.InfoDiagnostic(Id, 1, "Tag 'exception' should be placed before tag 'postcondition'")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestCodeFixReordersTags()
    {
        const string Source = """
            namespace Sample;

            public static class Records
            {
                /// <summary>Reads records.</summary>
                /// <postcondition condition="result > 0">C1.</postcondition>
                /// <param name="x">The count.</param>
                /// <{|#0:exception|} cref="System.IO.IOException">
                /// B1 is
                /// described here.
                /// </exception>
                /// <returns>The result.</returns>
                ///
                ///   <postcondition condition="result > 1">C2.</postcondition>
                /// <precondition condition="x > 0" cref="System.ArgumentException">A1.</precondition>
                /// <nothrow/>
                public static int Read(int x) => x;
            }
            """;

        const string FixedSource = """
            namespace Sample;

            public static class Records
            {
                /// <summary>Reads records.</summary>
                /// <precondition condition="x > 0" cref="System.ArgumentException">A1.</precondition>
                /// <param name="x">The count.</param>
                /// <exception cref="System.IO.IOException">
                /// B1 is
                /// described here.
                /// </exception>
                /// <returns>The result.</returns>
                ///
                /// <nothrow/>
                /// <postcondition condition="result > 0">C1.</postcondition>
                ///   <postcondition condition="result > 1">C2.</postcondition>
                public static int Read(int x) => x;
            }
            """;

        await AnalyzerVerifier.VerifyEditorConfigCodeFixAsync<ContractTagOrderAnalyzer, ContractTagOrderCodeFixProvider>(
            Source,
            FixedSource,
            string.Empty,
            AnalyzerVerifier.InfoDiagnostic(Id, 0, "Tag 'exception' should be placed before tag 'postcondition'")).ConfigureAwait(false);
    }

    [Test]
    public async Task TestCodeFixUsesConfiguredOrder()
        => await AnalyzerVerifier.VerifyEditorConfigCodeFixAsync<ContractTagOrderAnalyzer, ContractTagOrderCodeFixProvider>(
            CreateMethod(Precondition, MarkedException, Postcondition),
            CreateMethod(Postcondition, Exception, Precondition),
            CreateConfig("postcondition, exception, precondition"),
            AnalyzerVerifier.InfoDiagnostic(Id, 0, "Tag 'exception' should be placed before tag 'precondition'")).ConfigureAwait(false);

    [Test]
    public async Task TestCodeFixReordersTagsOfEachComment()
    {
        const string Source = $$"""
            namespace Sample;

            public class Records
            {
                /// {{Postcondition}}
                /// {{MarkedPrecondition}}
                public int First;

                /// {{Postcondition}}
                /// <{|#1:exception|} cref="System.IO.IOException">B.</exception>
                public int Second;
            }
            """;

        const string FixedSource = $$"""
            namespace Sample;

            public class Records
            {
                /// {{Precondition}}
                /// {{Postcondition}}
                public int First;

                /// {{Exception}}
                /// {{Postcondition}}
                public int Second;
            }
            """;

        await AnalyzerVerifier.VerifyEditorConfigCodeFixAsync<ContractTagOrderAnalyzer, ContractTagOrderCodeFixProvider>(
            Source,
            FixedSource,
            string.Empty,
            AnalyzerVerifier.InfoDiagnostic(Id, 0, PreconditionBeforePostcondition),
            AnalyzerVerifier.InfoDiagnostic(Id, 1, "Tag 'exception' should be placed before tag 'postcondition'")).ConfigureAwait(false);
    }

    [TestCase("* ")]
    [TestCase("")]
    public async Task TestCodeFixReordersTagsOfDelimitedComment(string prefix)
    {
        string Source = $$"""
            namespace Sample;

            public class Records
            {
                /**
                 {{prefix}}{{Postcondition}}
                 {{prefix}}{{MarkedPrecondition}}
                 */
                public int First;
            }
            """;

        string FixedSource = $$"""
            namespace Sample;

            public class Records
            {
                /**
                 {{prefix}}{{Precondition}}
                 {{prefix}}{{Postcondition}}
                 */
                public int First;
            }
            """;

        await AnalyzerVerifier.VerifyEditorConfigCodeFixAsync<ContractTagOrderAnalyzer, ContractTagOrderCodeFixProvider>(
            Source,
            FixedSource,
            string.Empty,
            AnalyzerVerifier.InfoDiagnostic(Id, 0, PreconditionBeforePostcondition)).ConfigureAwait(false);
    }

    [TestCase($"/// {Postcondition}{MarkedPrecondition}")]
    [TestCase($"/// {Postcondition}<br/>\n/// {MarkedPrecondition}")]
    [TestCase($"/// {Postcondition}\n/// <br/>{MarkedPrecondition}")]
    [TestCase($"/// {Postcondition} text\n/// {MarkedPrecondition}")]
    [TestCase($"/// {Postcondition}\n/// text {MarkedPrecondition}")]
    [TestCase($"/// {Postcondition}\n/// * {MarkedPrecondition}")]
    [TestCase($"/// {Postcondition}\n/// {MarkedPrecondition}\n/// {Exception} text")]
    [TestCase($"/** {Postcondition}\n * {MarkedPrecondition}\n */")]
    [TestCase($"/**\n * {Postcondition}\n * {MarkedPrecondition} */")]
    [TestCase($"/**\n * {Postcondition}\n * text {MarkedPrecondition}\n */")]
    public async Task TestCodeFixIsNotOfferedIfTagSharesLine(string comment)
        => await AnalyzerVerifier.VerifyEditorConfigNoCodeFixAsync<ContractTagOrderAnalyzer, ContractTagOrderCodeFixProvider>(
            $"namespace Sample;\n\npublic class Records\n{{\n{comment}\npublic int First;\n}}\n",
            string.Empty,
            AnalyzerVerifier.InfoDiagnostic(Id, 0, PreconditionBeforePostcondition)).ConfigureAwait(false);

    [Test]
    public async Task TestCodeFixIsNotOfferedIfEndTagIsMissing()
        => await AnalyzerVerifier.VerifyEditorConfigNoCodeFixAsync<ContractTagOrderAnalyzer, ContractTagOrderCodeFixProvider>(
            CreateMethod(Postcondition, """<{|#0:precondition|} condition="x > 0" cref="System.ArgumentException">A."""),
            string.Empty,
            AnalyzerVerifier.InfoDiagnostic(Id, 0, PreconditionBeforePostcondition)).ConfigureAwait(false);

    private static string CreateConfig(string order)
        => $"root = true\n\n[*.cs]\ncsharpv_contract_tag_order = {order}\n";

    private static string CreateMethod(params IEnumerable<string> tags)
        => $$"""
            namespace Sample;

            public static class Records
            {
                /// <summary>Reads records.</summary>
            {{string.Concat(tags.Select(tag => $"    /// {tag}\n"))}}
                public static int Read(int x) => x;
            }
            """;
}
