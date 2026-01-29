using System.ComponentModel;
using System.Text;
using ILSpy.Mcp.Domain.Services;
using ILSpy.Mcp.Transport.Mcp.Errors;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

namespace ILSpy.Mcp.Transport.Mcp.Tools;

/// <summary>
/// MCP tool handler for decompiling methods via ILSpy RPC.
/// </summary>
[McpServerToolType]
public sealed class RpcDecompileMethodTool
{
    private readonly IRpcClient? _rpcClient;
    private readonly ILogger<RpcDecompileMethodTool> _logger;

    public RpcDecompileMethodTool(
        ILogger<RpcDecompileMethodTool> logger,
        IRpcClient? rpcClient = null)
    {
        _logger = logger;
        _rpcClient = rpcClient;
    }

    [McpServerTool(Name = "rpc_decompile_method")]
    [Description("Decompile a specific method from an assembly currently loaded in ILSpy. Use this when you want to see the decompiled source code of a single method.")]
    public async Task<string> ExecuteAsync(
        [Description("Name of the assembly (without extension, e.g., 'MyLibrary')")] string assemblyName,
        [Description("Full name of the type containing the method (e.g., 'MyNamespace.MyClass')")] string typeName,
        [Description("Name of the method to decompile")] string methodName,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_rpcClient == null)
            {
                return "ILSpy RPC mode is not enabled. Start with --ilspy-rpc argument to connect to ILSpy.\n" +
                       "Example: ILSpy.Mcp.exe --ilspy-rpc http://localhost:9001\n\n" +
                       "Alternatively, use the 'decompile_method' tool with a direct file path.";
            }

            var status = await _rpcClient.GetStatusAsync(cancellationToken);
            if (!status.IsConnected)
            {
                return $"Cannot connect to ILSpy RPC server at {_rpcClient.BaseUrl}.\n" +
                       $"Error: {status.ErrorMessage}\n\n" +
                       "Make sure ILSpy is running with RPC server enabled.";
            }

            var code = await _rpcClient.DecompileMethodAsync(assemblyName, typeName, methodName, cancellationToken);

            if (string.IsNullOrWhiteSpace(code))
            {
                return $"No code returned for method '{methodName}' in type '{typeName}' of assembly '{assemblyName}'.\n" +
                       "The method may not exist or may not be accessible.";
            }

            var sb = new StringBuilder();
            sb.AppendLine($"## Decompiled Method: {typeName}.{methodName}");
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
            _logger.LogWarning(ex, "Failed to decompile method {MethodName} from {TypeName} via RPC", methodName, typeName);
            throw new McpToolException("DECOMPILE_FAILED", ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in rpc_decompile_method tool");
            throw new McpToolException("INTERNAL_ERROR", $"An unexpected error occurred: {ex.Message}");
        }
    }
}
