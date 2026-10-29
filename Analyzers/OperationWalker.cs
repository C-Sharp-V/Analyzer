namespace CSharpV.Analyzers;

using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

/// <summary>
/// Enumerates the operations of a function, without those of the functions it contains.
/// </summary>
internal static class OperationWalker
{
    /// <summary>
    /// Gets an operation and its descendants, in source order, skipping the bodies of anonymous and local functions.
    /// </summary>
    /// <param name="root">The root operation.</param>
    /// <returns>The operations.</returns>
    public static IEnumerable<IOperation> GetOperations(IOperation root)
    {
        Stack<IOperation> PendingStack = new();
        PendingStack.Push(root);

        while (PendingStack.Count > 0)
        {
            IOperation Operation = PendingStack.Pop();
            yield return Operation;

            foreach (IOperation Child in Operation.ChildOperations.Reverse())
                if (Child is not (IAnonymousFunctionOperation or ILocalFunctionOperation))
                    PendingStack.Push(Child);
        }
    }
}
