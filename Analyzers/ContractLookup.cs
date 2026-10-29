namespace CSharpV.Analyzers;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using CSharpV.Contracts.Catalog;
using CSharpV.Models;
using Microsoft.CodeAnalysis;

/// <summary>
/// Finds, in the contract catalog, the exceptions that a method of a referenced assembly can throw.
/// </summary>
internal static class ContractLookup
{
    private const string MethodIdPrefix = "M:";

    /// <summary>
    /// Gets the exceptions that a method can throw, when the contract catalog lists them all.
    /// </summary>
    /// <param name="compilation">The compilation that references the method.</param>
    /// <param name="method">The method.</param>
    /// <param name="exceptionList">Upon return, the full names of the exceptions the method can throw, if they are all known.</param>
    /// <returns><see langword="true"/> if the catalog has a contract for the method that lists all the exceptions it can throw; otherwise, <see langword="false"/>.</returns>
    public static bool TryGetExceptions(Compilation compilation, IMethodSymbol method, out ImmutableArray<FullTypeName> exceptionList)
    {
        exceptionList = [];
        HashSet<string> VisitedSet = [];
        IMethodSymbol? Current = method.OriginalDefinition;

        while (Current is not null && TryGetContract(Current, VisitedSet, out MethodContract Contract))
        {
            if (Contract.InheritDoc is null)
            {
                // Only a contract that states the method throws nothing else lists all the exceptions it can throw.
                if (!Contract.NoThrow)
                    return false;

                exceptionList = [.. Contract.Preconditions.Select(precondition => precondition.Exception), .. Contract.Exceptions];
                return true;
            }

            Current = Contract.InheritDoc == FullMethodName.Empty
                ? GetInheritedMethod(Current)
                : FindMethod(compilation, Contract.InheritDoc);
        }

        return false;
    }

    private static bool TryGetContract(IMethodSymbol method, HashSet<string> visitedSet, out MethodContract contract)
    {
        contract = MethodContract.Empty;
        string? Id = method.GetDocumentationCommentId();

        if (Id is null || !Id.StartsWith(MethodIdPrefix, StringComparison.Ordinal) || !visitedSet.Add(Id))
            return false;

        AssemblyIdentity Assembly = method.ContainingAssembly.Identity;

        return TrySelectVersion(Assembly, out Version? CatalogVersion) &&
               ContractCatalog.TryGetMethodContract(Assembly.Name, CatalogVersion, Id[MethodIdPrefix.Length..], out contract);
    }

    private static bool TrySelectVersion(AssemblyIdentity assembly, out Version catalogVersion)
    {
        catalogVersion = assembly.Version;

        if (assembly.Name.Length == 0 || !ContractCatalog.TryGetAssemblyVersionList(assembly.Name, out ImmutableArray<Version> VersionList))
            return false;

        // The exact version if the catalog has it, otherwise the closest lower version, otherwise the closest higher version.
        Version? Lower = VersionList.LastOrDefault(version => version <= assembly.Version);
        catalogVersion = Lower ?? VersionList[0];
        return true;
    }

    private static IMethodSymbol? GetInheritedMethod(IMethodSymbol method)
    {
        if (method.OverriddenMethod is IMethodSymbol Overridden)
            return Overridden.OriginalDefinition;

        foreach (INamedTypeSymbol Interface in method.ContainingType.AllInterfaces)
            foreach (IMethodSymbol Member in Interface.GetMembers().OfType<IMethodSymbol>())
                if (SymbolEqualityComparer.Default.Equals(method.ContainingType.FindImplementationForInterfaceMember(Member)?.OriginalDefinition, method))
                    return Member.OriginalDefinition;

        return null;
    }

    private static IMethodSymbol? FindMethod(Compilation compilation, FullMethodName name)
        => DocumentationCommentId.GetFirstSymbolForDeclarationId($"{MethodIdPrefix}{name.Namespace}.{name.TypeName}.{name.Signature}", compilation) as IMethodSymbol;
}
