namespace CSharpV.Analyzers;

using System.Collections.Immutable;
using System.Diagnostics;

/// <summary>
/// Represents a contract tag and the code members it covers.
/// </summary>
/// <param name="Tag">The contract tag.</param>
/// <param name="Members">The code members the tag covers, according to its <c>accessor</c> attribute.</param>
[DebuggerDisplay("{Tag.Tag.LocalName,nq}")]
internal sealed record CoveredTag(ContractTag Tag, ImmutableArray<CodeMember> Members);
