using System.ComponentModel;
using McpFun.Shared.Configuration;
using McpFun.Shared.Models;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using Octokit;

namespace McpFun.GitHub.Tools;

[McpServerToolType]
public sealed class WorkflowTools
{
    private readonly IGitHubClient _github;
    private readonly GitHubSettings _settings;

    public WorkflowTools(IGitHubClient github, IOptions<GitHubSettings> settings)
    {
        _github = github;
        _settings = settings.Value;
    }

    [McpServerTool(Name = "list_workflows"), Description(
        "List GitHub Actions workflows defined in a repository.")]
    public async Task<string> ListWorkflows(
        [Description("Repository name")] string repo,
        [Description("Repository owner (uses default if not specified)")] string? owner = null)
    {
        var repoOwner = owner ?? _settings.DefaultOwner;

        var workflows = await _github.Actions.Workflows.List(repoOwner, repo);

        var results = workflows.Workflows.Select(w => new
        {
            Id = w.Id,
            Name = w.Name,
            State = w.State.StringValue,
            Path = w.Path,
            Url = w.HtmlUrl
        });

        return ToolResult.ToJson(results);
    }

    [McpServerTool(Name = "get_workflow_runs"), Description(
        "Get recent runs for a GitHub Actions workflow.")]
    public async Task<string> GetWorkflowRuns(
        [Description("Repository name")] string repo,
        [Description("Workflow ID or filename (e.g. 'ci.yml')")] string workflowId,
        [Description("Filter by status: queued, in_progress, completed")] string? status = null,
        [Description("Filter by branch name")] string? branch = null,
        [Description("Repository owner (uses default if not specified)")] string? owner = null)
    {
        var repoOwner = owner ?? _settings.DefaultOwner;

        var request = new WorkflowRunsRequest();

        if (!string.IsNullOrWhiteSpace(branch))
            request.Branch = branch;

        if (!string.IsNullOrWhiteSpace(status))
        {
            request.Status = status.ToLowerInvariant() switch
            {
                "queued" => CheckRunStatusFilter.Queued,
                "in_progress" => CheckRunStatusFilter.InProgress,
                "completed" => CheckRunStatusFilter.Completed,
                _ => (CheckRunStatusFilter?)null
            };
        }

        // Try to parse as long (workflow ID) first, fall back to filename string
        WorkflowRunsResponse runs;
        if (long.TryParse(workflowId, out var numericId))
        {
            runs = await _github.Actions.Workflows.Runs.ListByWorkflow(
                repoOwner, repo, numericId, request);
        }
        else
        {
            runs = await _github.Actions.Workflows.Runs.ListByWorkflow(
                repoOwner, repo, workflowId, request);
        }

        var results = runs.WorkflowRuns.Take(10).Select(r => new
        {
            Id = r.Id,
            Name = r.Name,
            Status = r.Status.StringValue,
            Conclusion = r.Conclusion?.StringValue ?? "in progress",
            Branch = r.HeadBranch,
            CommitMessage = r.HeadCommit?.Message?.Split('\n').FirstOrDefault(),
            TriggeredBy = r.TriggeringActor?.Login,
            Started = r.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
            Duration = r.UpdatedAt.HasValue
                ? (r.UpdatedAt.Value - r.CreatedAt).ToString(@"mm\:ss")
                : "running"
        });

        return ToolResult.ToJson(results);
    }

    [McpServerTool(Name = "trigger_workflow"), Description(
        "Trigger a GitHub Actions workflow dispatch event.")]
    public async Task<string> TriggerWorkflow(
        [Description("Repository name")] string repo,
        [Description("Workflow ID or filename (e.g. 'deploy.yml')")] string workflowId,
        [Description("Git ref (branch or tag) to run on (default: main)")] string @ref = "main",
        [Description("Repository owner (uses default if not specified)")] string? owner = null)
    {
        var repoOwner = owner ?? _settings.DefaultOwner;

        var dispatch = new CreateWorkflowDispatch(@ref);

        if (long.TryParse(workflowId, out var numericId))
        {
            await _github.Actions.Workflows.CreateDispatch(
                repoOwner, repo, numericId, dispatch);
        }
        else
        {
            await _github.Actions.Workflows.CreateDispatch(
                repoOwner, repo, workflowId, dispatch);
        }

        return ToolResult.Summary(
            ("Workflow", workflowId),
            ("Ref", @ref),
            ("Repository", $"{repoOwner}/{repo}"),
            ("Status", "Dispatched - workflow run will appear shortly"));
    }
}
