namespace CSharpV.Analyzers;

using Microsoft.CodeAnalysis;

/// <summary>
/// Provides the types that the analysis of exceptions needs, as found in a compilation.
/// </summary>
/// <param name="compilation">The compilation.</param>
internal sealed class KnownTypes(Compilation compilation)
{
    /// <summary>
    /// Gets the <see cref="System.Exception"/> type.
    /// </summary>
    public INamedTypeSymbol? Exception { get; } = compilation.GetTypeByMetadataName("System.Exception");

    /// <summary>
    /// Gets the <see cref="System.DivideByZeroException"/> type.
    /// </summary>
    public INamedTypeSymbol? DivideByZero { get; } = compilation.GetTypeByMetadataName("System.DivideByZeroException");

    /// <summary>
    /// Gets the <see cref="System.OverflowException"/> type.
    /// </summary>
    public INamedTypeSymbol? Overflow { get; } = compilation.GetTypeByMetadataName("System.OverflowException");

    /// <summary>
    /// Gets the <see cref="System.IndexOutOfRangeException"/> type.
    /// </summary>
    public INamedTypeSymbol? IndexOutOfRange { get; } = compilation.GetTypeByMetadataName("System.IndexOutOfRangeException");

    /// <summary>
    /// Gets the <see cref="System.ArgumentOutOfRangeException"/> type.
    /// </summary>
    public INamedTypeSymbol? ArgumentOutOfRange { get; } = compilation.GetTypeByMetadataName("System.ArgumentOutOfRangeException");

    /// <summary>
    /// Gets the <see cref="System.ArrayTypeMismatchException"/> type.
    /// </summary>
    public INamedTypeSymbol? ArrayTypeMismatch { get; } = compilation.GetTypeByMetadataName("System.ArrayTypeMismatchException");

    /// <summary>
    /// Gets the <see cref="System.InvalidCastException"/> type.
    /// </summary>
    public INamedTypeSymbol? InvalidCast { get; } = compilation.GetTypeByMetadataName("System.InvalidCastException");

    /// <summary>
    /// Gets the <see cref="System.InvalidOperationException"/> type.
    /// </summary>
    public INamedTypeSymbol? InvalidOperation { get; } = compilation.GetTypeByMetadataName("System.InvalidOperationException");

    /// <summary>
    /// Gets the <c>System.Runtime.CompilerServices.SwitchExpressionException</c> type, or <see cref="System.InvalidOperationException"/> if the framework doesn't have it.
    /// </summary>
    public INamedTypeSymbol? SwitchExpression { get; } = compilation.GetTypeByMetadataName("System.Runtime.CompilerServices.SwitchExpressionException") ?? compilation.GetTypeByMetadataName("System.InvalidOperationException");

    /// <summary>
    /// Gets the <see cref="System.TypeInitializationException"/> type.
    /// </summary>
    public INamedTypeSymbol? TypeInitialization { get; } = compilation.GetTypeByMetadataName("System.TypeInitializationException");

    /// <summary>
    /// Gets the <see cref="System.NullReferenceException"/> type.
    /// </summary>
    public INamedTypeSymbol? NullReference { get; } = compilation.GetTypeByMetadataName("System.NullReferenceException");

    /// <summary>
    /// Gets the <see cref="System.IDisposable"/> type.
    /// </summary>
    public INamedTypeSymbol? Disposable { get; } = compilation.GetTypeByMetadataName("System.IDisposable");

    /// <summary>
    /// Gets the <c>System.IAsyncDisposable</c> type.
    /// </summary>
    public INamedTypeSymbol? AsyncDisposable { get; } = compilation.GetTypeByMetadataName("System.IAsyncDisposable");

    /// <summary>
    /// Gets the <see cref="System.Threading.Monitor"/> type.
    /// </summary>
    public INamedTypeSymbol? Monitor { get; } = compilation.GetTypeByMetadataName("System.Threading.Monitor");
}
