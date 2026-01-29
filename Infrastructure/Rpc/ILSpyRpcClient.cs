using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ILSpy.Mcp.Domain.Services;
using Microsoft.Extensions.Logging;

namespace ILSpy.Mcp.Infrastructure.Rpc;

/// <summary>
/// HTTP client for communicating with ILSpy RPC server.
/// </summary>
public sealed class ILSpyRpcClient : IRpcClient, IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ILSpyRpcClient> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public string BaseUrl { get; }

    public ILSpyRpcClient(string baseUrl, ILogger<ILSpyRpcClient> logger)
    {
        BaseUrl = baseUrl.TrimEnd('/');
        _logger = logger;
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(BaseUrl),
            Timeout = TimeSpan.FromSeconds(30)
        };
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    public async Task<RpcStatusResult> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync("/api/status", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new RpcStatusResult
                {
                    IsConnected = false,
                    Version = "",
                    ErrorMessage = $"HTTP {(int)response.StatusCode}: {response.ReasonPhrase}"
                };
            }

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var status = JsonSerializer.Deserialize<StatusResponse>(content, _jsonOptions);

            return new RpcStatusResult
            {
                IsConnected = true,
                Version = status?.Version ?? "unknown",
                LoadedAssemblyCount = status?.LoadedAssemblyCount ?? 0
            };
        }
        catch (HttpRequestException ex)
        {
            _logger.LogDebug(ex, "Failed to connect to ILSpy RPC server at {BaseUrl}", BaseUrl);
            return new RpcStatusResult
            {
                IsConnected = false,
                Version = "",
                ErrorMessage = $"Connection failed: {ex.Message}"
            };
        }
        catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
        {
            return new RpcStatusResult
            {
                IsConnected = false,
                Version = "",
                ErrorMessage = "Connection timed out"
            };
        }
    }

    public async Task<IReadOnlyList<RpcAssemblyInfo>> GetLoadedAssembliesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync("/api/assemblies", cancellationToken);
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var assemblies = JsonSerializer.Deserialize<List<AssemblyResponse>>(content, _jsonOptions);

            return assemblies?.Select(a => new RpcAssemblyInfo
            {
                Name = a.Name ?? "",
                FullPath = a.FullPath ?? "",
                Version = a.Version,
                TypeCount = a.TypeCount
            }).ToList() ?? new List<RpcAssemblyInfo>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get loaded assemblies from ILSpy");
            throw new InvalidOperationException($"Failed to get loaded assemblies: {ex.Message}", ex);
        }
    }

    public async Task<RpcSelectedNode?> GetSelectedNodeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync("/api/selected", cancellationToken);

            if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var node = JsonSerializer.Deserialize<SelectedNodeResponse>(content, _jsonOptions);

            if (node == null)
                return null;

            return new RpcSelectedNode
            {
                NodeType = node.NodeType ?? "Unknown",
                AssemblyName = node.AssemblyName,
                TypeName = node.TypeName,
                MemberName = node.MemberName,
                DisplayName = node.DisplayName
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get selected node from ILSpy");
            throw new InvalidOperationException($"Failed to get selected node: {ex.Message}", ex);
        }
    }

    public async Task<string> DecompileTypeAsync(string assemblyName, string typeName, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new DecompileRequest
            {
                AssemblyName = assemblyName,
                TypeName = typeName
            };

            var response = await _httpClient.PostAsJsonAsync("/api/decompile/type", request, _jsonOptions, cancellationToken);
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<DecompileResponse>(content, _jsonOptions);

            return result?.Code ?? "";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to decompile type {TypeName} from {AssemblyName}", typeName, assemblyName);
            throw new InvalidOperationException($"Failed to decompile type: {ex.Message}", ex);
        }
    }

    public async Task<string> DecompileMethodAsync(string assemblyName, string typeName, string methodName, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new DecompileMethodRequest
            {
                AssemblyName = assemblyName,
                TypeName = typeName,
                MethodName = methodName
            };

            var response = await _httpClient.PostAsJsonAsync("/api/decompile/method", request, _jsonOptions, cancellationToken);
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<DecompileResponse>(content, _jsonOptions);

            return result?.Code ?? "";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to decompile method {MethodName} from {TypeName}", methodName, typeName);
            throw new InvalidOperationException($"Failed to decompile method: {ex.Message}", ex);
        }
    }

    public async Task<IReadOnlyList<RpcTypeInfo>> GetTypesAsync(string assemblyName, string? namespaceFilter = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new GetTypesRequest
            {
                AssemblyName = assemblyName,
                NamespaceFilter = namespaceFilter
            };

            var response = await _httpClient.PostAsJsonAsync("/api/types", request, _jsonOptions, cancellationToken);
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var types = JsonSerializer.Deserialize<List<TypeResponse>>(content, _jsonOptions);

            return types?.Select(t => new RpcTypeInfo
            {
                FullName = t.FullName ?? "",
                ShortName = t.ShortName ?? "",
                Namespace = t.Namespace,
                Kind = t.Kind ?? "Class"
            }).ToList() ?? new List<RpcTypeInfo>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get types from {AssemblyName}", assemblyName);
            throw new InvalidOperationException($"Failed to get types: {ex.Message}", ex);
        }
    }

    public async Task<IReadOnlyList<RpcSearchResult>> SearchAsync(string searchTerm, string? memberKind = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new SearchRequest
            {
                SearchTerm = searchTerm,
                MemberKind = memberKind
            };

            var response = await _httpClient.PostAsJsonAsync("/api/search", request, _jsonOptions, cancellationToken);
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var results = JsonSerializer.Deserialize<List<SearchResultResponse>>(content, _jsonOptions);

            return results?.Select(r => new RpcSearchResult
            {
                AssemblyName = r.AssemblyName ?? "",
                TypeName = r.TypeName ?? "",
                MemberName = r.MemberName ?? "",
                MemberKind = r.MemberKind ?? "Method",
                Signature = r.Signature ?? ""
            }).ToList() ?? new List<RpcSearchResult>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to search for {SearchTerm}", searchTerm);
            throw new InvalidOperationException($"Failed to search: {ex.Message}", ex);
        }
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }

    // Request/Response DTOs
    private sealed class StatusResponse
    {
        public string? Version { get; set; }
        public int LoadedAssemblyCount { get; set; }
    }

    private sealed class AssemblyResponse
    {
        public string? Name { get; set; }
        public string? FullPath { get; set; }
        public string? Version { get; set; }
        public int TypeCount { get; set; }
    }

    private sealed class SelectedNodeResponse
    {
        public string? NodeType { get; set; }
        public string? AssemblyName { get; set; }
        public string? TypeName { get; set; }
        public string? MemberName { get; set; }
        public string? DisplayName { get; set; }
    }

    private sealed class DecompileRequest
    {
        public string AssemblyName { get; set; } = "";
        public string TypeName { get; set; } = "";
    }

    private sealed class DecompileMethodRequest
    {
        public string AssemblyName { get; set; } = "";
        public string TypeName { get; set; } = "";
        public string MethodName { get; set; } = "";
    }

    private sealed class DecompileResponse
    {
        public string? Code { get; set; }
    }

    private sealed class GetTypesRequest
    {
        public string AssemblyName { get; set; } = "";
        public string? NamespaceFilter { get; set; }
    }

    private sealed class TypeResponse
    {
        public string? FullName { get; set; }
        public string? ShortName { get; set; }
        public string? Namespace { get; set; }
        public string? Kind { get; set; }
    }

    private sealed class SearchRequest
    {
        public string SearchTerm { get; set; } = "";
        public string? MemberKind { get; set; }
    }

    private sealed class SearchResultResponse
    {
        public string? AssemblyName { get; set; }
        public string? TypeName { get; set; }
        public string? MemberName { get; set; }
        public string? MemberKind { get; set; }
        public string? Signature { get; set; }
    }
}
