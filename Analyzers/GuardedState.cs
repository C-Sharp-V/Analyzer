namespace CSharpV.Analyzers;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

/// <summary>
/// Finds the state of a class that no other assembly can write.
/// </summary>
internal static class GuardedState
{
    private const string FriendAttributeName = "System.Runtime.CompilerServices.InternalsVisibleToAttribute";
    private static readonly string[] TestSuffixes = [".Test", ".Tests", ".UnitTests", ".IntegrationTests"];

    /// <summary>
    /// Checks whether other assemblies can write a field or a property of a class.
    /// </summary>
    /// <param name="type">The class that declares the field or the property.</param>
    /// <param name="writer">The field, or the <c>set</c> accessor of the property.</param>
    /// <returns><see langword="true"/> if other assemblies can write the field or the property; otherwise, <see langword="false"/>.</returns>
    public static bool IsWritableFromOtherAssemblies(INamedTypeSymbol type, ISymbol writer)
    {
        bool HasFriend = HasProductFriend(type.ContainingAssembly);

        return ImplementsInterface(type, writer) ||
               (IsAccessibleFromOtherAssemblies(writer, HasFriend) && (HasFriend || !IsWritableByDerivedTypesOnly(writer) || GetTypeAndDerivedTypes(type).Any(IsDerivableFromOtherAssemblies)));
    }

    /// <summary>
    /// Checks whether a member implements a member of an interface, in the class that declares it or in a derived class of the assembly. Only a public member can, unless the implementation is explicit.
    /// </summary>
    /// <param name="type">A class of the assembly that has the member.</param>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true"/> if the member implements a member of an interface; otherwise, <see langword="false"/>.</returns>
    public static bool ImplementsInterface(INamedTypeSymbol type, ISymbol member)
        => member.DeclaredAccessibility == Accessibility.Public &&
           GetTypeAndDerivedTypes(type).Any(derivedType =>
               derivedType.AllInterfaces.SelectMany(implementedInterface => implementedInterface.GetMembers())
                                        .Any(interfaceMember => SymbolEqualityComparer.Default.Equals(derivedType.FindImplementationForInterfaceMember(interfaceMember)?.OriginalDefinition, member.OriginalDefinition)));

    // The code of a test assembly is not part of the product, and is trusted to keep the invariants.
    private static bool HasProductFriend(IAssemblySymbol assembly)
        => assembly.GetAttributes().Any(attribute => attribute is { AttributeClass: INamedTypeSymbol AttributeType, ConstructorArguments: [{ Value: string FriendName }] } &&
                                                     AttributeType.ToDisplayString() == FriendAttributeName &&
                                                     !IsTestAssembly(FriendName));

    // The name of the assembly can be followed by its public key.
    private static bool IsTestAssembly(string friendName)
    {
        string Name = friendName.Split(',')[0].Trim();
        return TestSuffixes.Any(suffix => Name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsAccessibleFromOtherAssemblies(ISymbol symbol, bool hasFriend)
    {
        for (ISymbol? Current = symbol; Current is not null; Current = Current.ContainingType)
            if (Current.DeclaredAccessibility == Accessibility.Private || (!hasFriend && Current.DeclaredAccessibility is Accessibility.Internal or Accessibility.ProtectedAndInternal))
                return false;

        return true;
    }

    // For an assembly without friend, where what is internal is not accessible from other assemblies.
    private static bool IsWritableByDerivedTypesOnly(ISymbol writer)
        => writer.DeclaredAccessibility is Accessibility.Protected or Accessibility.ProtectedOrInternal;

    private static bool IsDerivableFromOtherAssemblies(INamedTypeSymbol type)
        => !type.IsSealed && type.InstanceConstructors.Any(constructor => IsAccessibleFromOtherAssemblies(constructor, hasFriend: false));

    private static IEnumerable<INamedTypeSymbol> GetTypeAndDerivedTypes(INamedTypeSymbol type)
        => GetTypes(type.ContainingAssembly.GlobalNamespace).Where(candidate => IsSameOrDerived(candidate, type));

    private static bool IsSameOrDerived(INamedTypeSymbol candidate, INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? Current = candidate; Current is not null; Current = Current.BaseType)
            if (SymbolEqualityComparer.Default.Equals(Current.OriginalDefinition, type.OriginalDefinition))
                return true;

        return false;
    }

    private static IEnumerable<INamedTypeSymbol> GetTypes(INamespaceOrTypeSymbol container)
    {
        Stack<INamespaceOrTypeSymbol> PendingStack = new([container]);

        while (PendingStack.Count > 0)
        {
            INamespaceOrTypeSymbol Current = PendingStack.Pop();

            if (Current is INamedTypeSymbol Type)
                yield return Type;

            foreach (INamespaceOrTypeSymbol Member in Current.GetMembers().OfType<INamespaceOrTypeSymbol>())
                PendingStack.Push(Member);
        }
    }
}
