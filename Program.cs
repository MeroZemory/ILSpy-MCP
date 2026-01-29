using ILSpy.Mcp.Application.Configuration;
using ILSpy.Mcp.Application.Services;
using ILSpy.Mcp.Application.UseCases;
using ILSpy.Mcp.Domain.Services;
using ILSpy.Mcp.Infrastructure.Decompiler;
using ILSpy.Mcp.Infrastructure.Rpc;
using ILSpy.Mcp.Transport.Mcp.Tools;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

// Parse command line arguments for --ilspy-rpc
string? ilspyRpcUrl = null;
for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--ilspy-rpc" && i + 1 < args.Length)
    {
        ilspyRpcUrl = args[i + 1];
        break;
    }
    else if (args[i].StartsWith("--ilspy-rpc="))
    {
        ilspyRpcUrl = args[i].Substring("--ilspy-rpc=".Length);
        break;
    }
}

var builder = Host.CreateApplicationBuilder(args);

// Configure logging to stderr
builder.Logging.AddConsole(consoleLogOptions =>
{
    consoleLogOptions.LogToStandardErrorThreshold = LogLevel.Trace;
});

// Configure options
builder.Services.Configure<ILSpyOptions>(options =>
{
    builder.Configuration.GetSection(ILSpyOptions.SectionName).Bind(options);
    if (!string.IsNullOrEmpty(ilspyRpcUrl))
    {
        options.ILSpyRpcUrl = ilspyRpcUrl;
    }
});

// Configure MCP server
var mcpBuilder = builder.Services.AddMcpServer();
mcpBuilder.WithStdioServerTransport();
mcpBuilder.WithToolsFromAssembly();

// Register application services
builder.Services.AddSingleton<ITimeoutService, TimeoutService>();

// Register domain services (ports)
builder.Services.AddScoped<IDecompilerService, ILSpyDecompilerService>();

// Register RPC client if URL is provided
if (!string.IsNullOrEmpty(ilspyRpcUrl))
{
    builder.Services.AddSingleton<IRpcClient>(sp =>
    {
        var logger = sp.GetRequiredService<ILogger<ILSpyRpcClient>>();
        return new ILSpyRpcClient(ilspyRpcUrl, logger);
    });
}

// Register application use cases
builder.Services.AddScoped<DecompileTypeUseCase>();
builder.Services.AddScoped<DecompileMethodUseCase>();
builder.Services.AddScoped<ListAssemblyTypesUseCase>();
builder.Services.AddScoped<AnalyzeAssemblyUseCase>();
builder.Services.AddScoped<GetTypeMembersUseCase>();
builder.Services.AddScoped<FindTypeHierarchyUseCase>();
builder.Services.AddScoped<SearchMembersByNameUseCase>();
builder.Services.AddScoped<FindExtensionMethodsUseCase>();

// Register MCP tool handlers (original file-based tools)
builder.Services.AddScoped<DecompileTypeTool>();
builder.Services.AddScoped<DecompileMethodTool>();
builder.Services.AddScoped<ListAssemblyTypesTool>();
builder.Services.AddScoped<AnalyzeAssemblyTool>();
builder.Services.AddScoped<GetTypeMembersTool>();
builder.Services.AddScoped<FindTypeHierarchyTool>();
builder.Services.AddScoped<SearchMembersByNameTool>();
builder.Services.AddScoped<FindExtensionMethodsTool>();

// Register RPC-based MCP tool handlers
builder.Services.AddScoped<ILSpyStatusTool>();
builder.Services.AddScoped<GetLoadedAssembliesTool>();
builder.Services.AddScoped<GetSelectedNodeTool>();
builder.Services.AddScoped<RpcDecompileTypeTool>();
builder.Services.AddScoped<RpcDecompileMethodTool>();
builder.Services.AddScoped<RpcListTypesTool>();
builder.Services.AddScoped<RpcSearchTool>();

await builder.Build().RunAsync();
