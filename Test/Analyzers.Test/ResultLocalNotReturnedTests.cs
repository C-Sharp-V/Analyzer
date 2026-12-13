extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using ResultLocalAnalyzer = Analyzers::CSharpV.Analyzers.ResultLocalAnalyzer;

[TestFixture]
internal sealed class ResultLocalNotReturnedTests
{
    private const string Id = "CSV1003";
    private const string Message = "Method 'Compute' declares a local variable 'result' but returns another expression";

    [TestCase("int", "int result = x * 2; {|#0:return result + 1;|}")]
    [TestCase("int", "int result = x; if (x > 0) {|#0:return 0;|} return result;")]
    [TestCase("int", "int count = 0, result = x; {|#0:return count;|}")]
    [TestCase("int", "using System.IO.MemoryStream result = new(); {|#0:return (int)result.Length;|}")]
    [TestCase("int", "const int result = 1; {|#0:return x;|}")]
    [TestCase("int", "int result = x; {|#0:return result++;|}")]
    [TestCase("string", "string @result = string.Empty; {|#0:return x.ToString(System.Globalization.CultureInfo.InvariantCulture);|}")]
    public async Task TestReportsReturnOfAnotherExpression(string returnType, string body)
    {
        await AnalyzerVerifier.VerifyAsync<ResultLocalAnalyzer>(
            CreateSource(returnType, body),
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, Message)).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsEachReturn()
    {
        const string Body = "int result = x; if (x > 0) {|#0:return 1;|} {|#1:return 2;|}";

        await AnalyzerVerifier.VerifyAsync<ResultLocalAnalyzer>(
            CreateSource("int", Body),
            isCSharpV: true,
            AnalyzerVerifier.Diagnostic(Id, 0, Message),
            AnalyzerVerifier.Diagnostic(Id, 1, Message)).ConfigureAwait(false);
    }

    [Test]
    public async Task TestReportsWithPostcondition()
    {
        const string Source = """
            namespace Sample;

            public static class Calculator
            {
                /// <postcondition condition="result >= 0">The result is not negative.</postcondition>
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
            AnalyzerVerifier.Diagnostic(Id, 0, Message)).ConfigureAwait(false);
    }

    [TestCase("int", "int result = x; return result;")]
    [TestCase("int", "int result = x; return (result);")]
    [TestCase("string", "string? result = x.ToString(System.Globalization.CultureInfo.InvariantCulture); return result!;")]
    [TestCase("int", "return result + x;")]
    [TestCase("int", "return x;")]
    [TestCase("int", "if (!int.TryParse(\"1\", out int result)) return 0; return result + x;")]
    [TestCase("int", "object o = x; if (o is int result) return result + 1; return 0;")]
    [TestCase("int", "foreach (int result in new[] { x }) return result + 1; return 0;")]
    [TestCase("int", "for (int result = 0; result < x; result++) return result + 1; return 0;")]
    [TestCase("int", "try { return 10 / x; } catch (System.DivideByZeroException result) { return result.HResult; }")]
    [TestCase("int", "using (System.IO.MemoryStream result = new()) { return (int)result.Length; }")]
    [TestCase("int", "(int result, int error) = (x, 0); return result + error;")]
    [TestCase("int", "if (x > 0) { int result = x; return result + 1; } return 0;")]
    [TestCase("int", "System.Func<int> Function = () => { int result = x; return result + 1; }; return Function();")]
    [TestCase("int", "return Local(); int Local() { int result = x; return result + 1; }")]
    [TestCase("int", "int result = x; System.Func<int> Function = () => { return result + 1; }; return result;")]
    [TestCase("void", "int result = x; if (result > 0) return;")]
    [TestCase("System.Collections.Generic.IEnumerable<int>", "int result = x; yield return result + 1;")]
    public async Task TestNotReported(string returnType, string body)
        => await AnalyzerVerifier.VerifyAsync<ResultLocalAnalyzer>(CreateSource(returnType, body), isCSharpV: true).ConfigureAwait(false);

    [Test]
    public async Task TestNotReportedWithExpressionBody()
    {
        const string Source = """
            namespace Sample;

            public static class Calculator
            {
                public static int Compute(int x) => x is int result ? result + 1 : 0;
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ResultLocalAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }

    [Test]
    public async Task TestNotReportedWithStandardCompiler()
        => await AnalyzerVerifier.VerifyAsync<ResultLocalAnalyzer>(CreateSource("int", "int result = x; return x;"), isCSharpV: false).ConfigureAwait(false);

    private static string CreateSource(string returnType, string body) => $$"""
        #nullable enable

        namespace Sample;

        public class Calculator
        {
            private int result;

            public {{returnType}} Compute(int x)
            {
                {{body}}
            }
        }
        """;

    [TestCase("return ref result;")]
    [TestCase("return ref (result);")]
    public async Task TestIgnoresReferenceToResultLocal(string statement)
    {
        string Source = $$"""
            namespace Sample;

            public static class Items
            {
                public static ref int GetFirst(int[] items)
                {
                    ref int result = ref items[0];
                    {{statement}}
                }
            }
            """;

        await AnalyzerVerifier.VerifyAsync<ResultLocalAnalyzer>(Source, isCSharpV: true).ConfigureAwait(false);
    }
}
