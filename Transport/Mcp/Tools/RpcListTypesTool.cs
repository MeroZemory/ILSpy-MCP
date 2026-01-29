using System.ComponentModel;
using System.Text;
using ILSpy.Mcp.Domain.Services;
using ILSpy.Mcp.Transport.Mcp.Errors;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

namespace ILSpy.Mcp.Transport.Mcp.Tools;

/// <summary>
/// MCP tool handler for listing types from an assembly via ILSpy RPC.
/// </summary>
[McpServerToolType]
public sealed class RpcListTypesTool
{
    private readonly IRpcClient? _rpcClient;
    private readonly ILogger<RpcListTypesTool> _logger;

    public RpcListTypesTool(
        ILogger<RpcListTypesTool> logger,
        IRpcClient? rpcClient = null)
    {
        _logger = logger;
        _rpcClient = rpcClient;
    }

    [McpServerTool(Name = "rpc_list_types")]
    [Description("List all types in an assembly currently loaded in ILSpy. Can optionally filter by namespace.")]
    public async Task<string> ExecuteAsync(
        [Description("Name of the assembly (without extension, e.g., 'MyLibrary')")] string assemblyName,
        [Description("Optional namespace filter to narrow down results")] string? namespaceFilter = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_rpcClient == null)
            {
                return "ILSpy RPC mode is not enabled. Start with --ilspy-rpc argument to connect to ILSpy.\n" +
                       "Example: ILSpy.Mcp.exe --ilspy-rpc http://localhost:9001\n\n" +
                       "Alternatively, use the 'list_assembly_types' tool with a direct file path.";
            }

            var status = await _rpcClient.GetStatusAsync(cancellationToken);
            if (!status.IsConnected)
            {
                return $"Cannot connect to ILSpy RPC server at {_rpcClient.BaseUrl}.\n" +
                       $"Error: {status.ErrorMessage}\n\n" +
                       "Make sure ILSpy is running with RPC server enabled.";
            }

            var types = await _rpcClient.GetTypesAsync(assemblyName, namespaceFilter, cancellationToken);

            if (types.Count == 0)
            {
                var msg = string.IsNullOrEmpty(namespaceFilter)
                    ? $"No types found in assembly '{assemblyName}'."
                    : $"No types found in assembly '{assemblyName}' matching namespace '{namespaceFilter}'.";
                return msg;
            }

            var sb = new StringBuilder();
            sb.AppendLine($"## Types in {assemblyName}");
            if (!string.IsNullOrEmpty(namespaceFilter))
            {
                sb.AppendLine($"**Filter:** {namespaceFilter}");
            }
            sb.AppendLine($"**Total:** {types.Count} type(s)");
            sb.AppendLine();

            // Group by namespace
            var grouped = types.GroupBy(t => t.Namespace ?? "(global)").OrderBy(g => g.Key);

            foreach (var group in grouped)
            {
                sb.AppendLine($"### {group.Key}");
                foreach (var type in group.OrderBy(t => t.ShortName))
                {
                    sb.AppendLine($"- `{type.ShortName}` ({type.Kind})");
                }
                sb.AppendLine();
            }

            return sb.ToString();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to list types from {AssemblyName} via RPC", assemblyName);
            throw new McpToolException("LIST_TYPES_FAILED", ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in rpc_list_types tool");
            throw new McpToolException("INTERNAL_ERROR", $"An unexpected error occurred: {ex.Message}");
        }
    }
}
