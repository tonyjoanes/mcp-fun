using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol.Transport;

// ---------------------------------------------------------------------------
// McpFun Demo Client
// ---------------------------------------------------------------------------
// This client demonstrates connecting to an MCP server and invoking tools.
// It's useful for testing your MCP servers outside of an AI host like Claude.
//
// Usage:
//   dotnet run -- <server-command> [server-args...]
//
// Examples:
//   dotnet run -- dotnet run --project ../McpFun.GitHub
//   dotnet run -- dotnet run --project ../McpFun.AzureDevOps
// ---------------------------------------------------------------------------

if (args.Length == 0)
{
    Console.WriteLine("McpFun Demo Client");
    Console.WriteLine("==================");
    Console.WriteLine();
    Console.WriteLine("Usage: dotnet run -- <server-command> [server-args...]");
    Console.WriteLine();
    Console.WriteLine("Examples:");
    Console.WriteLine("  dotnet run -- dotnet run --project ../McpFun.GitHub");
    Console.WriteLine("  dotnet run -- dotnet run --project ../McpFun.AzureDevOps");
    return;
}

var serverCommand = args[0];
var serverArgs = args.Length > 1 ? args[1..] : Array.Empty<string>();

Console.WriteLine($"Connecting to MCP server: {serverCommand} {string.Join(' ', serverArgs)}");
Console.WriteLine();

// Create a stdio transport that launches the server as a subprocess
var transportOptions = new StdioClientTransportOptions
{
    Command = serverCommand,
    Arguments = serverArgs
};

var transport = new StdioClientTransport(transportOptions);

// Connect the MCP client
await using var client = await McpClientFactory.CreateAsync(transport);

// Display server info
Console.WriteLine("Connected successfully!");
Console.WriteLine();

// ---------------------------------------------------------------------------
// Discover available tools
// ---------------------------------------------------------------------------
Console.WriteLine("Available Tools:");
Console.WriteLine(new string('-', 60));

var tools = await client.ListToolsAsync();
foreach (var tool in tools)
{
    Console.WriteLine($"  {tool.Name}");
    Console.WriteLine($"    {tool.Description}");
    Console.WriteLine();
}

// ---------------------------------------------------------------------------
// Interactive tool calling loop
// ---------------------------------------------------------------------------
Console.WriteLine(new string('=', 60));
Console.WriteLine("Interactive Mode - call tools by name");
Console.WriteLine("Type 'quit' to exit, 'list' to show tools again");
Console.WriteLine(new string('=', 60));
Console.WriteLine();

while (true)
{
    Console.Write("Tool name> ");
    var toolName = Console.ReadLine()?.Trim();

    if (string.IsNullOrEmpty(toolName))
        continue;

    if (toolName.Equals("quit", StringComparison.OrdinalIgnoreCase))
        break;

    if (toolName.Equals("list", StringComparison.OrdinalIgnoreCase))
    {
        foreach (var t in tools)
            Console.WriteLine($"  {t.Name} - {t.Description}");
        Console.WriteLine();
        continue;
    }

    var matchingTool = tools.FirstOrDefault(t =>
        t.Name.Equals(toolName, StringComparison.OrdinalIgnoreCase));

    if (matchingTool == null)
    {
        Console.WriteLine($"  Unknown tool: {toolName}");
        Console.WriteLine();
        continue;
    }

    // Collect arguments
    var arguments = new Dictionary<string, object>();
    Console.WriteLine($"  Enter arguments for '{matchingTool.Name}' (empty line to execute):");

    while (true)
    {
        Console.Write("  param=value> ");
        var input = Console.ReadLine()?.Trim();

        if (string.IsNullOrEmpty(input))
            break;

        var eqIndex = input.IndexOf('=');
        if (eqIndex > 0)
        {
            var key = input[..eqIndex].Trim();
            var value = input[(eqIndex + 1)..].Trim();
            arguments[key] = value;
        }
        else
        {
            Console.WriteLine("    Format: paramName=value");
        }
    }

    Console.WriteLine($"  Calling {matchingTool.Name}...");

    try
    {
        var result = await client.CallToolAsync(matchingTool.Name, arguments);

        Console.WriteLine("  Result:");
        foreach (var content in result.Content)
        {
            Console.WriteLine($"    {content.Text}");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"  Error: {ex.Message}");
    }

    Console.WriteLine();
}

Console.WriteLine("Goodbye!");
