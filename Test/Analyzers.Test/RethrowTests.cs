extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Threading.Tasks;
using NUnit.Framework;
using UndocumentedExceptionAnalyzer = Analyzers::CSharpV.Analyzers.UndocumentedExceptionAnalyzer;

[TestFixture]
internal sealed class RethrowTests
{
    private const string Id = "CSV1001";

    // A throw; statement rethrows the exception of the nearest catch clause, and only that one.
    [TestCase("catch (IOException) { try { Use(); } catch (InvalidOperationException) { throw; } }")]
    [TestCase("catch (IOException) { try { Use(); } catch { throw; } }")]
    [TestCase("catch (IOException ex) { Func<string> read = () => throw ex; }")]
    [TestCase("catch (IOException ex) { return; _ = ex.Message ?? throw ex; }")]
    [TestCase("catch (IOException ex) { _ = ex.Message ?? throw new InvalidOperationException(); }")]
    public async Task TestIgnoresThrowThatDoesNotRethrow(string clause)
    {
        string Source = CreateSource("throw new IOException();", clause);

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(Source, isCSharpV: false).ConfigureAwait(false);
    }

    [TestCase("catch (IOException) { throw; }")]
    [TestCase("catch (IOException ex) { throw ex; }")]
    [TestCase("catch (IOException ex) { throw (ex); }")]
    [TestCase("catch (IOException ex) { throw ex!; }")]
    [TestCase("catch (IOException ex) { _ = ex.Message ?? throw ex; }")]
    [TestCase("catch (IOException ex) { try { Use(); } catch (InvalidOperationException) { throw ex; } }")]
    [TestCase("catch (IOException) { try { throw; } finally { Use(); } }")]
    public async Task TestReportsRethrow(string clause)
    {
        string Source = CreateSource("{|#0:throw new IOException();|}", clause);

        await AnalyzerVerifier.VerifyAsync<UndocumentedExceptionAnalyzer>(
            Source,
            isCSharpV: false,
            AnalyzerVerifier.Diagnostic(Id, 0, "Method 'Read' may throw 'IOException', which is not documented")).ConfigureAwait(false);
    }

    private static string CreateSource(string statement, string clause) => $$"""
        using System;
        using System.IO;

        namespace Sample;

        public static class Files
        {
            /// <exception cref="InvalidOperationException">The file is closed.</exception>
            public static void Read()
            {
                try
                {
                    {{statement}}
                }
                {{clause}}
            }

            private static void Use()
            {
            }
        }
        """;
}
