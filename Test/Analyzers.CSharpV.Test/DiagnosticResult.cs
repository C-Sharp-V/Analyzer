namespace Microsoft.CodeAnalysis.Testing;

using System.Diagnostics;

// Stands for the type of the testing library of Roslyn, so that the test files of the Roslyn host also compile in this project.
// The testing library cannot be used here, since it is built on a version of the workspaces that needs the matching compiler.
[DebuggerDisplay("{Id,nq} #{Location}")]
internal sealed record DiagnosticResult(string Id, int Location, string Message);
