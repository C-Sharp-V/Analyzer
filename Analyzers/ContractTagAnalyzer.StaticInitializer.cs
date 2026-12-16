namespace CSharpV.Analyzers;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis.CSharp;

/// <content>
/// Initializes the static fields, which are not mutated in mutation tests: their initializers run once in the test process, before the mutant is active, so no test can see their mutations.
/// </content>
public sealed partial class ContractTagAnalyzer
{
    // In a postcondition, an out parameter and the structure that a constructor creates are assigned, but the compiler sees them at the beginning of the body: an unassigned out parameter (CS0269), a field of it (CS0170),
    // and, before C# 11, the structure (CS0188), an auto-property of it (CS9014) and a field of it (CS9015).
    private static readonly ImmutableHashSet<string> UnassignedStateIds = ["CS0269", "CS0170", "CS0188", "CS9014", "CS9015"];

    // The host is the same for the whole process. In an editor, it is the editor's own copy of Roslyn, even for a project built with the C#V compiler.
    private static readonly bool IsOldKnown = SyntaxFacts.GetText(OldKeywordKind) == OldKeyword;
    private static readonly bool IsImpliesKnown = SyntaxFacts.GetText(ImpliesKeywordKind) == ImpliesKeyword;
}
