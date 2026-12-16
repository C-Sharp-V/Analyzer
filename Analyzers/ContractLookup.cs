namespace CSharpV.Analyzers;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;
using CSharpV.Contracts.Catalog;
using CSharpV.Models;
using Microsoft.CodeAnalysis;

/// <summary>
/// Finds, in the contract catalog, the exceptions that a method or an accessor of a referenced assembly can throw.
/// </summary>
internal static class ContractLookup
{
    private const string MethodIdPrefix = "M:";
    private const string PropertyIdPrefix = "P:";

    /// <summary>
    /// Gets the exceptions that a method can throw, when the contract catalog lists them all.
    /// The contract of an accessor is the contract of that accessor in the contract of its property or indexer.
    /// </summary>
    /// <param name="compilation">The compilation that references the method.</param>
    /// <param name="method">The method.</param>
    /// <param name="exceptionList">Upon return, the full names of the exceptions the method can throw, if they are all known.</param>
    /// <returns><see langword="true"/> if the catalog has a contract for the method that lists all the exceptions it can throw; otherwise, <see langword="false"/>.</returns>
    public static bool TryGetExceptions(Compilation compilation, IMethodSymbol method, out ImmutableArray<FullTypeName> exceptionList)
    {
        IMethodSymbol Method = method.OriginalDefinition;

        // A method associated with a property is one of its accessors.
        return Method.AssociatedSymbol is IPropertySymbol Property
            ? TryGetAccessorExceptions(compilation, Property, isGetter: Method.MethodKind == MethodKind.PropertyGet, out exceptionList)
            : TryGetMethodExceptions(compilation, Method, out exceptionList);
    }

    /// <summary>
    /// Completes an inherited contract with a local contract, as far as the exceptions that the member can throw are concerned.
    /// The postconditions and the exceptions other than those of preconditions are not combined.
    /// </summary>
    /// <param name="local">The local contract.</param>
    /// <param name="inherited">The inherited contract.</param>
    /// <returns>The contract with the preconditions and the throw behavior of the effective contract.</returns>
    internal static MemberContract Complete(MemberContract local, MemberContract inherited)
        => local with
        {
            Preconditions = local.Preconditions.IsEmpty ? inherited.Preconditions : local.Preconditions,
            ThrowBehavior = local.ThrowBehavior == ThrowBehavior.Unspecified ? inherited.ThrowBehavior : local.ThrowBehavior,
        };

    private static bool TryGetMethodExceptions(Compilation compilation, IMethodSymbol method, out ImmutableArray<FullTypeName> exceptionList)
    {
        exceptionList = [];
        HashSet<string> VisitedSet = [];
        MemberContract Effective = MemberContract.Empty;
        IMethodSymbol? Current = method;

        while (Current is not null && TryGetMethodContract(Current, VisitedSet, out MethodContract Entry))
        {
            Effective = Complete(Effective, Entry.Contract);

            if (Entry.InheritDoc is null)
                return TryGetExceptionList(Effective, out exceptionList);

            Current = Entry.InheritDoc == FullMemberName.Empty
                ? GetInheritedMethod(Current)
                : FindMember<IMethodSymbol>(compilation, MethodIdPrefix, Entry.InheritDoc);
        }

        return false;
    }

    private static bool TryGetAccessorExceptions(Compilation compilation, IPropertySymbol property, bool isGetter, out ImmutableArray<FullTypeName> exceptionList)
    {
        exceptionList = [];
        HashSet<string> VisitedSet = [];
        MemberContract Effective = MemberContract.Empty;
        IPropertySymbol? Current = property;

        while (Current is not null && TryGetPropertyContract(Current, VisitedSet, out PropertyContract Entry))
        {
            MemberContract? Contract = isGetter ? Entry.GetterContract : Entry.SetterContract;
            Effective = Complete(Effective, Contract ?? MemberContract.Empty);

            // A property contract that inherits nothing and has no contract for the accessor says nothing about it.
            if (Entry.InheritDoc is null)
                return Contract is not null && TryGetExceptionList(Effective, out exceptionList);

            Current = Entry.InheritDoc == FullMemberName.Empty
                ? GetInheritedProperty(Current)
                : FindMember<IPropertySymbol>(compilation, PropertyIdPrefix, Entry.InheritDoc);
        }

        return false;
    }

    private static bool TryGetExceptionList(MemberContract contract, out ImmutableArray<FullTypeName> exceptionList)
    {
        exceptionList = [];

        // Only a contract that states the member throws nothing else lists all the exceptions it can throw.
        if (contract.ThrowBehavior != ThrowBehavior.NoThrow)
            return false;

        exceptionList = [.. contract.Preconditions.Select(precondition => precondition.Exception)];
        return true;
    }

    private static bool TryGetMethodContract(IMethodSymbol method, HashSet<string> visitedSet, out MethodContract contract)
    {
        contract = MethodContract.Empty;

        return TryGetCatalogKey(method, MethodIdPrefix, visitedSet, out string AssemblyName, out Version CatalogVersion, out string Signature) &&
               ContractCatalog.TryGetMethodContract(AssemblyName, CatalogVersion, Signature, out contract);
    }

    private static bool TryGetPropertyContract(IPropertySymbol property, HashSet<string> visitedSet, out PropertyContract contract)
    {
        contract = PropertyContract.Empty;

        return TryGetCatalogKey(property, PropertyIdPrefix, visitedSet, out string AssemblyName, out Version CatalogVersion, out string Signature) &&
               ContractCatalog.TryGetPropertyContract(AssemblyName, CatalogVersion, Signature, out contract);
    }

    private static bool TryGetCatalogKey(ISymbol member, string idPrefix, HashSet<string> visitedSet, out string assemblyName, out Version catalogVersion, out string signature)
    {
        string? DocumentationCommentId = member.GetDocumentationCommentId();

        // ! Roslyn gives every method and property symbol a documentation comment ID, even a member that has no documentation comment.
        string Id = DocumentationCommentId!;

        Debug.Assert(DocumentationCommentId is not null, "A method or property symbol always has a documentation comment ID.");
        Debug.Assert(Id.StartsWith(idPrefix, StringComparison.Ordinal), "The documentation comment ID of a member always starts with the prefix of its kind.");

        AssemblyIdentity Assembly = member.ContainingAssembly.Identity;
        assemblyName = Assembly.Name;
        signature = Id[idPrefix.Length..];
        catalogVersion = Assembly.Version;

        return visitedSet.Add(Id) && TrySelectVersion(Assembly, out catalogVersion);
    }

    private static bool TrySelectVersion(AssemblyIdentity assembly, out Version catalogVersion)
    {
        catalogVersion = assembly.Version;

        Debug.Assert(assembly.Name.Length > 0, "Roslyn never gives an assembly an empty name.");

        // Stryker disable once Boolean : an assembly that the catalog doesn't have has no contract, so looking one up gives the same result as returning false.
        if (!ContractCatalog.TryGetAssemblyVersionList(assembly.Name, out ImmutableArray<Version> VersionList))
            return false;

        // The exact version if the catalog has it, otherwise the closest lower version, otherwise the closest higher version.
        Version? Lower = VersionList.LastOrDefault(version => version <= assembly.Version);
        catalogVersion = Lower ?? VersionList[0];
        return true;
    }

    private static IMethodSymbol? GetInheritedMethod(IMethodSymbol method)
        => method.OverriddenMethod?.OriginalDefinition ?? GetImplementedMember(method)?.OriginalDefinition;

    private static IPropertySymbol? GetInheritedProperty(IPropertySymbol property)
        => property.OverriddenProperty?.OriginalDefinition ?? GetImplementedMember(property)?.OriginalDefinition;

    private static T? GetImplementedMember<T>(T member)
        where T : class, ISymbol
    {
        foreach (INamedTypeSymbol Interface in member.ContainingType.AllInterfaces)
            foreach (T InterfaceMember in Interface.GetMembers().OfType<T>())
                if (SymbolEqualityComparer.Default.Equals(member.ContainingType.FindImplementationForInterfaceMember(InterfaceMember)?.OriginalDefinition, member))
                    return InterfaceMember;

        return null;
    }

    private static T? FindMember<T>(Compilation compilation, string idPrefix, FullMemberName name)
        where T : class, ISymbol
        => DocumentationCommentId.GetFirstSymbolForDeclarationId($"{idPrefix}{name.Namespace}.{name.TypeName}.{name.Signature}", compilation) as T;
}
