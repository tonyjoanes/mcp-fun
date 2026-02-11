using System.Text.Json;

namespace McpFun.Shared.Models;

/// <summary>
/// Helpers for formatting tool results as structured text for MCP responses.
/// </summary>
public static class ToolResult
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Serialise an object to a formatted JSON string suitable for tool output.
    /// </summary>
    public static string ToJson<T>(T value) =>
        JsonSerializer.Serialize(value, JsonOptions);

    /// <summary>
    /// Format a simple key-value summary.
    /// </summary>
    public static string Summary(params (string Label, string Value)[] items)
    {
        var lines = items.Select(i => $"{i.Label}: {i.Value}");
        return string.Join(Environment.NewLine, lines);
    }
}
