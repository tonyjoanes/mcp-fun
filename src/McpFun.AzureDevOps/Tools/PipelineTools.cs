using System.ComponentModel;
using System.Text;
using McpFun.Shared.Configuration;
using McpFun.Shared.Models;
using Microsoft.Extensions.Options;
using Microsoft.TeamFoundation.Build.WebApi;
using ModelContextProtocol.Server;

namespace McpFun.AzureDevOps.Tools;

[McpServerToolType]
public sealed class PipelineTools
{
    private readonly BuildHttpClient _buildClient;
    private readonly AzureDevOpsSettings _settings;

    public PipelineTools(
        BuildHttpClient buildClient,
        IOptions<AzureDevOpsSettings> settings)
    {
        _buildClient = buildClient;
        _settings = settings.Value;
    }

    [McpServerTool(Name = "list_pipelines"), Description(
        "List available build/release pipelines in the Azure DevOps project.")]
    public async Task<string> ListPipelines(
        [Description("Filter by folder path (optional)")] string? folder = null,
        [Description("Project name (uses default if not specified)")] string? project = null)
    {
        var proj = project ?? _settings.DefaultProject;

        var definitions = await _buildClient.GetDefinitionsAsync(
            project: proj,
            path: folder);

        var results = definitions.Select(d => new
        {
            Id = d.Id,
            Name = d.Name,
            Path = d.Path,
            Type = d.Type.ToString(),
            QueueStatus = d.QueueStatus.ToString(),
            LatestBuildId = d.LatestBuild?.Id,
            LatestBuildResult = d.LatestBuild?.Result?.ToString()
        });

        return ToolResult.ToJson(results);
    }

    [McpServerTool(Name = "get_build_status"), Description(
        "Get the status and results of recent builds for a pipeline.")]
    public async Task<string> GetBuildStatus(
        [Description("Pipeline/definition ID")] int pipelineId,
        [Description("Number of recent builds to return (default 5)")] int count = 5,
        [Description("Project name (uses default if not specified)")] string? project = null)
    {
        var proj = project ?? _settings.DefaultProject;

        var builds = await _buildClient.GetBuildsAsync(
            project: proj,
            definitions: new[] { pipelineId },
            top: count);

        var sb = new StringBuilder();
        sb.AppendLine($"Recent builds for pipeline {pipelineId}:");
        sb.AppendLine();

        foreach (var build in builds)
        {
            var status = build.Status?.ToString() ?? "Unknown";
            var result = build.Result?.ToString() ?? "In Progress";
            var duration = build.FinishTime.HasValue && build.StartTime.HasValue
                ? (build.FinishTime.Value - build.StartTime.Value).ToString(@"mm\:ss")
                : "running";

            sb.AppendLine($"  Build #{build.Id}");
            sb.AppendLine($"    Status: {status} | Result: {result}");
            sb.AppendLine($"    Branch: {build.SourceBranch?.Replace("refs/heads/", "")}");
            sb.AppendLine($"    Started: {build.StartTime:yyyy-MM-dd HH:mm}");
            sb.AppendLine($"    Duration: {duration}");
            sb.AppendLine($"    Triggered by: {build.RequestedBy?.DisplayName ?? "Unknown"}");
            sb.AppendLine();
        }

        return sb.ToString();
    }

    [McpServerTool(Name = "trigger_pipeline"), Description(
        "Queue a new run of a build pipeline, optionally on a specific branch.")]
    public async Task<string> TriggerPipeline(
        [Description("Pipeline/definition ID")] int pipelineId,
        [Description("Branch to build (default: main)")] string branch = "main",
        [Description("Project name (uses default if not specified)")] string? project = null)
    {
        var proj = project ?? _settings.DefaultProject;

        var definition = await _buildClient.GetDefinitionAsync(proj, pipelineId);

        var build = new Build
        {
            Definition = definition,
            Project = definition.Project,
            SourceBranch = branch.StartsWith("refs/heads/")
                ? branch
                : $"refs/heads/{branch}"
        };

        var queuedBuild = await _buildClient.QueueBuildAsync(build);

        return ToolResult.Summary(
            ("BuildId", queuedBuild.Id.ToString()),
            ("Pipeline", definition.Name),
            ("Branch", branch),
            ("Status", queuedBuild.Status?.ToString() ?? "Queued"),
            ("Url", queuedBuild.Url ?? ""));
    }
}
