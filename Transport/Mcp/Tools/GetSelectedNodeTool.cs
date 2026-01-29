using System.ComponentModel;
using System.Text;
using ILSpy.Mcp.Domain.Services;
using ILSpy.Mcp.Transport.Mcp.Errors;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

namespace ILSpy.Mcp.Transport.Mcp.Tools;

/// <summary>
/// MCP tool handler for getting the currently selected node in ILSpy.
/// </summary>
[McpServerToolType]
public sealed class GetSelectedNodeTool
{
    private readonly IRpcClient? _rpcClient;
    private readonly ILogger<GetSelectedNodeTool> _logger;

    public GetSelectedNodeTool(
        ILogger<GetSelectedNodeTool> logger,
        IRpcClient? rpcClient = null)
    {
        _logger = logger;
        _rpcClient = rpcClient;
    }

    [McpServerTool(Name = "get_selected_node")]
    [Description("Get information about the currently selected node in ILSpy's tree view. This shows what assembly, type, or member the user has selected.")]
    public async Task<string> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (_rpcClient == null)
            {
                return "ILSpy RPC mode is not enabled. Start with --ilspy-rpc argument to connect to ILSpy.\n" +
                       "Example: ILSpy.Mcp.exe --ilspy-rpc http://localhost:9001";
            }

            var status = await _rpcClient.GetStatusAsync(cancellationToken);
            if (!status.IsConnected)
            {
                return $"Cannot connect to ILSpy RPC server at {_rpcClient.BaseUrl}.\n" +
                       $"Error: {status.ErrorMessage}\n\n" +
                       "Make sure ILSpy is running with RPC server enabled.";
            }

            var selectedNode = await _rpcClient.GetSelectedNodeAsync(cancellationToken);

            if (selectedNode == null)
            {
                return "No node is currently selected in ILSpy.\n" +
                       "Select an assembly, namespace, type, or member in ILSpy's tree view.";
            }

            var sb = new StringBuilder();
            sb.AppendLine("## Currently Selected in ILSpy");
            sb.AppendLine();
            sb.AppendLine($"**Node Type:** {selectedNode.NodeType}");

            if (!string.IsNullOrEmpty(selectedNode.DisplayName))
            {
                sb.AppendLine($"**Display Name:** {selectedNode.DisplayName}");
            }

            if (!string.IsNullOrEmpty(selectedNode.AssemblyName))
            {
                sb.AppendLine($"**Assembly:** {selectedNode.AssemblyName}");
            }

            if (!string.IsNullOrEmpty(selectedNode.TypeName))
            {
                sb.AppendLine($"**Type:** {selectedNode.TypeName}");
            }

            if (!string.IsNullOrEmpty(selectedNode.MemberName))
            {
                sb.AppendLine($"**Member:** {selectedNode.MemberName}");
            }

            sb.AppendLine();

            // Provide suggestions based on node type
            switch (selectedNode.NodeType.ToLowerInvariant())
            {
                case "assembly":
                    sb.AppendLine("**Tip:** Use `rpc_list_types` to see all types in this assembly.");
                    break;
                case "type":
                case "class":
                case "interface":
                case "struct":
                case "enum":
                    sb.AppendLine("**Tip:** Use `rpc_decompile_type` to decompile this type.");
                    break;
                case "method":
                    sb.AppendLine("**Tip:** Use `rpc_decompile_method` to decompile this method.");
                    break;
            }

            return sb.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in get_selected_node tool");
            throw new McpToolException("INTERNAL_ERROR", $"An unexpected error occurred: {ex.Message}");
        }
    }
}
