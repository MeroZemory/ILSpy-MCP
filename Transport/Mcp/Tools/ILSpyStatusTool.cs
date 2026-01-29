using System.ComponentModel;
using System.Text;
using ILSpy.Mcp.Domain.Services;
using ILSpy.Mcp.Transport.Mcp.Errors;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

namespace ILSpy.Mcp.Transport.Mcp.Tools;

/// <summary>
/// MCP tool handler for checking ILSpy RPC connection status.
/// </summary>
[McpServerToolType]
public sealed class ILSpyStatusTool
{
    private readonly IRpcClient? _rpcClient;
    private readonly ILogger<ILSpyStatusTool> _logger;

    public ILSpyStatusTool(
        ILogger<ILSpyStatusTool> logger,
        IRpcClient? rpcClient = null)
    {
        _logger = logger;
        _rpcClient = rpcClient;
    }

    [McpServerTool(Name = "ilspy_status")]
    [Description("Check the connection status to ILSpy RPC server. Returns information about whether ILSpy is running and connected, its version, and how many assemblies are loaded.")]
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

            var sb = new StringBuilder();
            sb.AppendLine("## ILSpy RPC Status");
            sb.AppendLine();
            sb.AppendLine($"**Server URL:** {_rpcClient.BaseUrl}");
            sb.AppendLine($"**Connected:** {(status.IsConnected ? "Yes" : "No")}");

            if (status.IsConnected)
            {
                sb.AppendLine($"**ILSpy Version:** {status.Version}");
                sb.AppendLine($"**Loaded Assemblies:** {status.LoadedAssemblyCount}");
            }
            else
            {
                sb.AppendLine($"**Error:** {status.ErrorMessage}");
                sb.AppendLine();
                sb.AppendLine("Make sure ILSpy is running with RPC server enabled on the configured port.");
            }

            return sb.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in ilspy_status tool");
            throw new McpToolException("INTERNAL_ERROR", $"An unexpected error occurred: {ex.Message}");
        }
    }
}
