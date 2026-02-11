using McpFun.Shared.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.TeamFoundation.Build.WebApi;
using Microsoft.TeamFoundation.Core.WebApi;
using Microsoft.TeamFoundation.SourceControl.WebApi;
using Microsoft.TeamFoundation.WorkItemTracking.WebApi;
using Microsoft.VisualStudio.Services.Common;
using Microsoft.VisualStudio.Services.WebApi;
using ModelContextProtocol.Server;

var builder = Host.CreateApplicationBuilder(args);

// ---------------------------------------------------------------------------
// Configuration
// ---------------------------------------------------------------------------
builder.Services.Configure<AzureDevOpsSettings>(
    builder.Configuration.GetSection(AzureDevOpsSettings.SectionName));

// ---------------------------------------------------------------------------
// Azure DevOps clients (registered via VssConnection)
// ---------------------------------------------------------------------------
builder.Services.AddSingleton(sp =>
{
    var settings = sp.GetRequiredService<IOptions<AzureDevOpsSettings>>().Value;
    var credentials = new VssBasicCredential(string.Empty, settings.PersonalAccessToken);
    return new VssConnection(new Uri(settings.Organisation), credentials);
});

builder.Services.AddSingleton(sp =>
    sp.GetRequiredService<VssConnection>().GetClient<WorkItemTrackingHttpClient>());

builder.Services.AddSingleton(sp =>
    sp.GetRequiredService<VssConnection>().GetClient<GitHttpClient>());

builder.Services.AddSingleton(sp =>
    sp.GetRequiredService<VssConnection>().GetClient<BuildHttpClient>());

builder.Services.AddSingleton(sp =>
    sp.GetRequiredService<VssConnection>().GetClient<ProjectHttpClient>());

// ---------------------------------------------------------------------------
// MCP Server (stdio transport, auto-discover tools from this assembly)
// ---------------------------------------------------------------------------
builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

// Log to stderr so stdout stays clean for MCP JSON-RPC messages
builder.Logging.AddConsole(options =>
    options.LogToStandardErrorThreshold = LogLevel.Information);

await builder.Build().RunAsync();
