using System.ComponentModel;
using McpFun.Shared.Configuration;
using McpFun.Shared.Models;
using Microsoft.Extensions.Options;
using Microsoft.TeamFoundation.WorkItemTracking.WebApi;
using Microsoft.TeamFoundation.WorkItemTracking.WebApi.Models;
using Microsoft.VisualStudio.Services.WebApi.Patch;
using Microsoft.VisualStudio.Services.WebApi.Patch.Json;
using ModelContextProtocol.Server;

namespace McpFun.AzureDevOps.Tools;

[McpServerToolType]
public sealed class WorkItemTools
{
    private readonly WorkItemTrackingHttpClient _client;
    private readonly AzureDevOpsSettings _settings;

    public WorkItemTools(
        WorkItemTrackingHttpClient client,
        IOptions<AzureDevOpsSettings> settings)
    {
        _client = client;
        _settings = settings.Value;
    }

    [McpServerTool(Name = "create_work_item"), Description(
        "Create a new work item (Bug, Task, User Story, etc.) in Azure DevOps.")]
    public async Task<string> CreateWorkItem(
        [Description("Title of the work item")] string title,
        [Description("Work item type: Bug, Task, User Story, Epic, Feature")] string type = "Task",
        [Description("Detailed description (HTML supported)")] string? description = null,
        [Description("Person to assign the work item to")] string? assignedTo = null,
        [Description("Area path for categorisation")] string? areaPath = null,
        [Description("Project name (uses default if not specified)")] string? project = null)
    {
        var document = new JsonPatchDocument
        {
            new JsonPatchOperation
            {
                Operation = Operation.Add,
                Path = "/fields/System.Title",
                Value = title
            }
        };

        if (!string.IsNullOrWhiteSpace(description))
        {
            document.Add(new JsonPatchOperation
            {
                Operation = Operation.Add,
                Path = "/fields/System.Description",
                Value = description
            });
        }

        if (!string.IsNullOrWhiteSpace(assignedTo))
        {
            document.Add(new JsonPatchOperation
            {
                Operation = Operation.Add,
                Path = "/fields/System.AssignedTo",
                Value = assignedTo
            });
        }

        if (!string.IsNullOrWhiteSpace(areaPath))
        {
            document.Add(new JsonPatchOperation
            {
                Operation = Operation.Add,
                Path = "/fields/System.AreaPath",
                Value = areaPath
            });
        }

        var workItem = await _client.CreateWorkItemAsync(
            document,
            project ?? _settings.DefaultProject,
            type);

        return ToolResult.Summary(
            ("Id", workItem.Id?.ToString() ?? "unknown"),
            ("Type", type),
            ("Title", title),
            ("State", workItem.Fields["System.State"]?.ToString() ?? "New"),
            ("Url", workItem.Url ?? ""));
    }

    [McpServerTool(Name = "query_work_items"), Description(
        "Query work items using WIQL or simple filters. Returns matching work items.")]
    public async Task<string> QueryWorkItems(
        [Description("WIQL query string. If not provided, filters below are used.")] string? wiql = null,
        [Description("Filter by work item type (Bug, Task, User Story)")] string? type = null,
        [Description("Filter by state (New, Active, Resolved, Closed)")] string? state = null,
        [Description("Filter by assigned person")] string? assignedTo = null,
        [Description("Project name (uses default if not specified)")] string? project = null,
        [Description("Maximum results to return (default 20)")] int top = 20)
    {
        var proj = project ?? _settings.DefaultProject;

        if (string.IsNullOrWhiteSpace(wiql))
        {
            var conditions = new List<string> { $"[System.TeamProject] = '{proj}'" };

            if (!string.IsNullOrWhiteSpace(type))
                conditions.Add($"[System.WorkItemType] = '{type}'");

            if (!string.IsNullOrWhiteSpace(state))
                conditions.Add($"[System.State] = '{state}'");

            if (!string.IsNullOrWhiteSpace(assignedTo))
                conditions.Add($"[System.AssignedTo] = '{assignedTo}'");

            wiql = $"SELECT [System.Id], [System.Title], [System.State], " +
                   $"[System.AssignedTo], [System.WorkItemType] " +
                   $"FROM WorkItems WHERE {string.Join(" AND ", conditions)} " +
                   $"ORDER BY [System.ChangedDate] DESC";
        }

        var queryResult = await _client.QueryByWiqlAsync(
            new Wiql { Query = wiql },
            top: top);

        if (!queryResult.WorkItems.Any())
            return "No work items found matching the query.";

        var ids = queryResult.WorkItems.Select(wi => wi.Id).ToArray();
        var fields = new[] { "System.Id", "System.Title", "System.State",
                             "System.AssignedTo", "System.WorkItemType" };
        var workItems = await _client.GetWorkItemsAsync(ids, fields);

        var results = workItems.Select(wi => new
        {
            Id = wi.Id,
            Type = wi.Fields.GetValueOrDefault("System.WorkItemType", ""),
            Title = wi.Fields.GetValueOrDefault("System.Title", ""),
            State = wi.Fields.GetValueOrDefault("System.State", ""),
            AssignedTo = wi.Fields.GetValueOrDefault("System.AssignedTo", "Unassigned")
        });

        return ToolResult.ToJson(results);
    }

    [McpServerTool(Name = "update_work_item"), Description(
        "Update an existing work item's fields (title, state, assignment, add comment).")]
    public async Task<string> UpdateWorkItem(
        [Description("The work item ID to update")] int id,
        [Description("New title (leave empty to keep current)")] string? title = null,
        [Description("New state: New, Active, Resolved, Closed")] string? state = null,
        [Description("New assignee")] string? assignedTo = null,
        [Description("Comment to add to the work item")] string? comment = null)
    {
        var document = new JsonPatchDocument();

        if (!string.IsNullOrWhiteSpace(title))
        {
            document.Add(new JsonPatchOperation
            {
                Operation = Operation.Replace,
                Path = "/fields/System.Title",
                Value = title
            });
        }

        if (!string.IsNullOrWhiteSpace(state))
        {
            document.Add(new JsonPatchOperation
            {
                Operation = Operation.Replace,
                Path = "/fields/System.State",
                Value = state
            });
        }

        if (!string.IsNullOrWhiteSpace(assignedTo))
        {
            document.Add(new JsonPatchOperation
            {
                Operation = Operation.Replace,
                Path = "/fields/System.AssignedTo",
                Value = assignedTo
            });
        }

        if (!string.IsNullOrWhiteSpace(comment))
        {
            document.Add(new JsonPatchOperation
            {
                Operation = Operation.Add,
                Path = "/fields/System.History",
                Value = comment
            });
        }

        if (!document.Any())
            return "No changes specified. Provide at least one field to update.";

        var workItem = await _client.UpdateWorkItemAsync(document, id);

        return ToolResult.Summary(
            ("Id", workItem.Id?.ToString() ?? "unknown"),
            ("Title", workItem.Fields.GetValueOrDefault("System.Title", "")?.ToString() ?? ""),
            ("State", workItem.Fields.GetValueOrDefault("System.State", "")?.ToString() ?? ""),
            ("Updated", "true"));
    }
}
