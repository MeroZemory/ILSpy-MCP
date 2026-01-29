using System.ComponentModel;
using System.Text;
using ILSpy.Mcp.Domain.Services;
using ILSpy.Mcp.Transport.Mcp.Errors;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

namespace ILSpy.Mcp.Transport.Mcp.Tools;

/// <summary>
/// MCP tool handler for decompiling types via ILSpy RPC.
/// </summary>
[McpServerToolType]
public sealed class RpcDecompileTypeTool
{
    private readonly IRpcClient? _rpcClient;
    private readonly ILogger<RpcDecompileTypeTool> _logger;

    public RpcDecompileTypeTool(
        ILogger<RpcDecompileTypeTool> logger,
        IRpcClient? rpcClient = null)
    {
        _logger = logger;
        _rpcClient = rpcClient;
    }

    [McpServerTool(Name = "rpc_decompile_type")]
    [Description("Decompile a type from an assembly currently loaded in ILSpy. Use this when you want to see the decompiled source code of a class, interface, struct, or enum that's already open in ILSpy.")]
    public async Task<string> ExecuteAsync(
        [Description("Name of the assembly (without extension, e.g., 'MyLibrary')")] string assemblyName,
        [Description("Full name of the type to decompile (e.g., 'MyNamespace.MyClass')")] string typeName,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_rpcClient == null)
            {
                return "ILSpy RPC mode is not enabled. Start with --ilspy-rpc argument to connect to ILSpy.\n" +
                       "Example: ILSpy.Mcp.exe --ilspy-rpc http://localhost:9001\n\n" +
                       "Alternatively, use the 'decompile_type' tool with a direct file path.";
            }

            var status = await _rpcClient.GetStatusAsync(cancellationToken);
            if (!status.IsConnected)
            {
                return $"Cannot connect to ILSpy RPC server at {_rpcClient.BaseUrl}.\n" +
                       $"Error: {status.ErrorMessage}\n\n" +
                       "Make sure ILSpy is running with RPC server enabled.";
            }

            var code = await _rpcClient.DecompileTypeAsync(assemblyName, typeName, cancellationToken);

            if (string.IsNullOrWhiteSpace(code))
            {
                return $"No code returned for type '{typeName}' in assembly '{assemblyName}'.\n" +
                       "The type may not exist or may not be accessible.";
            }

            var sb = new StringBuilder();
            sb.AppendLine($"## Decompiled: {typeName}");
            sb.AppendLine($"**Assembly:** {assemblyName}");
            sb.AppendLine();
            sb.AppendLine("```csharp");
            sb.Append(code);
            if (!code.EndsWith('\n'))
            {
                sb.AppendLine();
            }
            sb.AppendLine("```");

            return sb.ToString();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to decompile type {TypeName} from {AssemblyName} via RPC", typeName, assemblyName);
            throw new McpToolException("DECOMPILE_FAILED", ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in rpc_decompile_type tool");
            throw new McpToolException("INTERNAL_ERROR", $"An unexpected error occurred: {ex.Message}");
        }
    }
}
