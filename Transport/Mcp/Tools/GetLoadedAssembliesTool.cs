using System.ComponentModel;
using System.Text;
using ILSpy.Mcp.Domain.Services;
using ILSpy.Mcp.Transport.Mcp.Errors;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

namespace ILSpy.Mcp.Transport.Mcp.Tools;

/// <summary>
/// MCP tool handler for listing assemblies currently loaded in ILSpy.
/// </summary>
[McpServerToolType]
public sealed class GetLoadedAssembliesTool
{
    private readonly IRpcClient? _rpcClient;
    private readonly ILogger<GetLoadedAssembliesTool> _logger;

    public GetLoadedAssembliesTool(
        ILogger<GetLoadedAssembliesTool> logger,
        IRpcClient? rpcClient = null)
    {
        _logger = logger;
        _rpcClient = rpcClient;
    }

    [McpServerTool(Name = "get_loaded_assemblies")]
    [Description("Get the list of assemblies currently loaded in ILSpy. This shows all assemblies that have been opened in the ILSpy application.")]
    public async Task<string> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (_rpcClient == null)
            {
                return "ILSpy RPC mode is not enabled. Start with --ilspy-rpc argument to connect to ILSpy.\n" +
                       "Example: ILSpy.Mcp.exe --ilspy-rpc http://localhost:9001\n\n" +
                       "Alternatively, use the 'analyze_assembly' tool with a direct file path.";
            }

            var status = await _rpcClient.GetStatusAsync(cancellationToken);
            if (!status.IsConnected)
            {
                return $"Cannot connect to ILSpy RPC server at {_rpcClient.BaseUrl}.\n" +
                       $"Error: {status.ErrorMessage}\n\n" +
                       "Make sure ILSpy is running with RPC server enabled.";
            }

            var assemblies = await _rpcClient.GetLoadedAssembliesAsync(cancellationToken);

            if (assemblies.Count == 0)
            {
                return "No assemblies are currently loaded in ILSpy.\n" +
                       "Open an assembly in ILSpy to start analyzing it.";
            }

            var sb = new StringBuilder();
            sb.AppendLine("## Loaded Assemblies in ILSpy");
            sb.AppendLine();
            sb.AppendLine($"Total: {assemblies.Count} assembly(s)");
            sb.AppendLine();

            foreach (var assembly in assemblies)
            {
                sb.AppendLine($"### {assembly.Name}");
                if (!string.IsNullOrEmpty(assembly.Version))
                {
                    sb.AppendLine($"- **Version:** {assembly.Version}");
                }
                sb.AppendLine($"- **Types:** {assembly.TypeCount}");
                sb.AppendLine($"- **Path:** `{assembly.FullPath}`");
                sb.AppendLine();
            }

            return sb.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in get_loaded_assemblies tool");
            throw new McpToolException("INTERNAL_ERROR", $"An unexpected error occurred: {ex.Message}");
        }
    }
}
