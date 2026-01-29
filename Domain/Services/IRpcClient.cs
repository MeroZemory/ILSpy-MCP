namespace ILSpy.Mcp.Domain.Services;

/// <summary>
/// Interface for RPC communication with ILSpy application.
/// </summary>
public interface IRpcClient
{
    /// <summary>
    /// Gets the base URL of the RPC server.
    /// </summary>
    string BaseUrl { get; }

    /// <summary>
    /// Checks if ILSpy RPC server is available.
    /// </summary>
    Task<RpcStatusResult> GetStatusAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the list of currently loaded assemblies in ILSpy.
    /// </summary>
    Task<IReadOnlyList<RpcAssemblyInfo>> GetLoadedAssembliesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets information about the currently selected node in ILSpy.
    /// </summary>
    Task<RpcSelectedNode?> GetSelectedNodeAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Decompiles a type by full name.
    /// </summary>
    Task<string> DecompileTypeAsync(string assemblyName, string typeName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Decompiles a method by full name.
    /// </summary>
    Task<string> DecompileMethodAsync(string assemblyName, string typeName, string methodName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all types in an assembly.
    /// </summary>
    Task<IReadOnlyList<RpcTypeInfo>> GetTypesAsync(string assemblyName, string? namespaceFilter = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches for members by name.
    /// </summary>
    Task<IReadOnlyList<RpcSearchResult>> SearchAsync(string searchTerm, string? memberKind = null, CancellationToken cancellationToken = default);
}

public sealed record RpcStatusResult
{
    public required bool IsConnected { get; init; }
    public required string Version { get; init; }
    public int LoadedAssemblyCount { get; init; }
    public string? ErrorMessage { get; init; }
}

public sealed record RpcAssemblyInfo
{
    public required string Name { get; init; }
    public required string FullPath { get; init; }
    public string? Version { get; init; }
    public int TypeCount { get; init; }
}

public sealed record RpcSelectedNode
{
    public required string NodeType { get; init; }
    public string? AssemblyName { get; init; }
    public string? TypeName { get; init; }
    public string? MemberName { get; init; }
    public string? DisplayName { get; init; }
}

public sealed record RpcTypeInfo
{
    public required string FullName { get; init; }
    public required string ShortName { get; init; }
    public string? Namespace { get; init; }
    public required string Kind { get; init; }
}

public sealed record RpcSearchResult
{
    public required string AssemblyName { get; init; }
    public required string TypeName { get; init; }
    public required string MemberName { get; init; }
    public required string MemberKind { get; init; }
    public required string Signature { get; init; }
}
