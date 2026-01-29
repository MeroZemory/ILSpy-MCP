using System.ComponentModel;
using System.Text;
using ILSpy.Mcp.Domain.Services;
using ILSpy.Mcp.Transport.Mcp.Errors;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

namespace ILSpy.Mcp.Transport.Mcp.Tools;

/// <summary>
/// MCP tool handler for searching across assemblies loaded in ILSpy via RPC.
/// </summary>
[McpServerToolType]
public sealed class RpcSearchTool
{
    private readonly IRpcClient? _rpcClient;
    private readonly ILogger<RpcSearchTool> _logger;

    public RpcSearchTool(
        ILogger<RpcSearchTool> logger,
        IRpcClient? rpcClient = null)
    {
        _logger = logger;
        _rpcClient = rpcClient;
    }

    [McpServerTool(Name = "rpc_search")]
    [Description("Search for types, methods, properties, fields, or events across all assemblies loaded in ILSpy. Useful for finding specific members when you don't know which type they're in.")]
    public async Task<string> ExecuteAsync(
        [Description("Search term to find in member names")] string searchTerm,
        [Description("Optional: Filter by member kind (method, property, field, event, type)")] string? memberKind = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_rpcClient == null)
            {
                return "ILSpy RPC mode is not enabled. Start with --ilspy-rpc argument to connect to ILSpy.\n" +
                       "Example: ILSpy.Mcp.exe --ilspy-rpc http://localhost:9001\n\n" +
                       "Alternatively, use the 'search_members_by_name' tool with a direct file path.";
            }

            var status = await _rpcClient.GetStatusAsync(cancellationToken);
            if (!status.IsConnected)
            {
                return $"Cannot connect to ILSpy RPC server at {_rpcClient.BaseUrl}.\n" +
                       $"Error: {status.ErrorMessage}\n\n" +
                       "Make sure ILSpy is running with RPC server enabled.";
            }

            var results = await _rpcClient.SearchAsync(searchTerm, memberKind, cancellationToken);

            if (results.Count == 0)
            {
                var msg = string.IsNullOrEmpty(memberKind)
                    ? $"No results found for '{searchTerm}'."
                    : $"No {memberKind}s found matching '{searchTerm}'.";
                return msg;
            }

            var sb = new StringBuilder();
            sb.AppendLine($"## Search Results for '{searchTerm}'");
            if (!string.IsNullOrEmpty(memberKind))
            {
                sb.AppendLine($"**Filter:** {memberKind}");
            }
            sb.AppendLine($"**Total:** {results.Count} result(s)");
            sb.AppendLine();

            // Group by assembly
            var grouped = results.GroupBy(r => r.AssemblyName).OrderBy(g => g.Key);

            foreach (var asmGroup in grouped)
            {
                sb.AppendLine($"### {asmGroup.Key}");

                // Sub-group by type
                var byType = asmGroup.GroupBy(r => r.TypeName).OrderBy(g => g.Key);
                foreach (var typeGroup in byType)
                {
                    sb.AppendLine($"**{typeGroup.Key}**");
                    foreach (var result in typeGroup)
                    {
                        sb.AppendLine($"- [{result.MemberKind}] `{result.Signature}`");
                    }
                }
                sb.AppendLine();
            }

            return sb.ToString();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to search for {SearchTerm} via RPC", searchTerm);
            throw new McpToolException("SEARCH_FAILED", ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in rpc_search tool");
            throw new McpToolException("INTERNAL_ERROR", $"An unexpected error occurred: {ex.Message}");
        }
    }
}
