using McpFun.Shared.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using Octokit;

var builder = Host.CreateApplicationBuilder(args);

// ---------------------------------------------------------------------------
// Configuration
// ---------------------------------------------------------------------------
builder.Services.Configure<GitHubSettings>(
    builder.Configuration.GetSection(GitHubSettings.SectionName));

// ---------------------------------------------------------------------------
// GitHub client (Octokit)
// ---------------------------------------------------------------------------
builder.Services.AddSingleton<IGitHubClient>(sp =>
{
    var settings = sp.GetRequiredService<IOptions<GitHubSettings>>().Value;
    return new GitHubClient(new ProductHeaderValue("McpFun"))
    {
        Credentials = new Credentials(settings.PersonalAccessToken)
    };
});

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
