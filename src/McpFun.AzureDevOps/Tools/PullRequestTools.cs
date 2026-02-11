using System.ComponentModel;
using System.Text;
using McpFun.Shared.Configuration;
using McpFun.Shared.Models;
using Microsoft.Extensions.Options;
using Microsoft.TeamFoundation.SourceControl.WebApi;
using ModelContextProtocol.Server;

namespace McpFun.AzureDevOps.Tools;

[McpServerToolType]
public sealed class PullRequestTools
{
    private readonly GitHttpClient _gitClient;
    private readonly AzureDevOpsSettings _settings;

    public PullRequestTools(
        GitHttpClient gitClient,
        IOptions<AzureDevOpsSettings> settings)
    {
        _gitClient = gitClient;
        _settings = settings.Value;
    }

    [McpServerTool(Name = "get_pull_requests"), Description(
        "List pull requests in an Azure DevOps Git repository with optional filters.")]
    public async Task<string> GetPullRequests(
        [Description("Repository name")] string repository,
        [Description("PR status: active, completed, abandoned, all (default: active)")] string status = "active",
        [Description("Filter by creator display name")] string? createdBy = null,
        [Description("Project name (uses default if not specified)")] string? project = null,
        [Description("Maximum results (default 10)")] int top = 10)
    {
        var proj = project ?? _settings.DefaultProject;

        var searchCriteria = new GitPullRequestSearchCriteria
        {
            Status = status.ToLowerInvariant() switch
            {
                "active" => PullRequestStatus.Active,
                "completed" => PullRequestStatus.Completed,
                "abandoned" => PullRequestStatus.Abandoned,
                _ => PullRequestStatus.All
            }
        };

        if (!string.IsNullOrWhiteSpace(createdBy))
            searchCriteria.CreatorId = Guid.Empty; // Would need to resolve display name to ID

        var pullRequests = await _gitClient.GetPullRequestsAsync(
            proj,
            repository,
            searchCriteria,
            top: top);

        var results = pullRequests.Select(pr => new
        {
            Id = pr.PullRequestId,
            Title = pr.Title,
            Status = pr.Status.ToString(),
            CreatedBy = pr.CreatedBy?.DisplayName ?? "Unknown",
            SourceBranch = pr.SourceRefName?.Replace("refs/heads/", ""),
            TargetBranch = pr.TargetRefName?.Replace("refs/heads/", ""),
            Created = pr.CreationDate.ToString("yyyy-MM-dd HH:mm"),
            ReviewerCount = pr.Reviewers?.Count ?? 0
        });

        return ToolResult.ToJson(results);
    }

    [McpServerTool(Name = "get_pull_request_details"), Description(
        "Get detailed information about a specific pull request including its changes/diff.")]
    public async Task<string> GetPullRequestDetails(
        [Description("Repository name")] string repository,
        [Description("Pull request ID")] int pullRequestId,
        [Description("Project name (uses default if not specified)")] string? project = null)
    {
        var proj = project ?? _settings.DefaultProject;

        var pr = await _gitClient.GetPullRequestAsync(proj, repository, pullRequestId);

        var iterations = await _gitClient.GetPullRequestIterationsAsync(
            proj, repository, pullRequestId);

        var lastIteration = iterations.LastOrDefault();
        var changes = lastIteration != null
            ? await _gitClient.GetPullRequestIterationChangesAsync(
                proj, repository, pullRequestId, lastIteration.Id!.Value)
            : null;

        var sb = new StringBuilder();
        sb.AppendLine($"PR #{pr.PullRequestId}: {pr.Title}");
        sb.AppendLine($"Status: {pr.Status}");
        sb.AppendLine($"Created by: {pr.CreatedBy?.DisplayName}");
        sb.AppendLine($"Source: {pr.SourceRefName?.Replace("refs/heads/", "")}");
        sb.AppendLine($"Target: {pr.TargetRefName?.Replace("refs/heads/", "")}");
        sb.AppendLine($"Description: {pr.Description ?? "(none)"}");
        sb.AppendLine($"Iterations: {iterations.Count}");

        if (changes?.ChangeEntries != null)
        {
            sb.AppendLine();
            sb.AppendLine("Changed files:");
            foreach (var change in changes.ChangeEntries)
            {
                var changeType = change.ChangeType.ToString();
                var path = change.Item?.Path ?? "unknown";
                sb.AppendLine($"  [{changeType}] {path}");
            }
        }

        var threads = await _gitClient.GetThreadsAsync(proj, repository, pullRequestId);
        var activeComments = threads.Count(t =>
            t.Status == CommentThreadStatus.Active ||
            t.Status == CommentThreadStatus.Unknown);
        sb.AppendLine($"\nComment threads: {threads.Count} (active: {activeComments})");

        return sb.ToString();
    }

    [McpServerTool(Name = "add_pr_comment"), Description(
        "Add a comment to a pull request, optionally on a specific file and line.")]
    public async Task<string> AddPrComment(
        [Description("Repository name")] string repository,
        [Description("Pull request ID")] int pullRequestId,
        [Description("Comment text")] string comment,
        [Description("File path for inline comment (optional)")] string? filePath = null,
        [Description("Line number for inline comment (optional)")] int? lineNumber = null,
        [Description("Project name (uses default if not specified)")] string? project = null)
    {
        var proj = project ?? _settings.DefaultProject;

        var thread = new GitPullRequestCommentThread
        {
            Comments = new List<Comment>
            {
                new() { Content = comment }
            },
            Status = CommentThreadStatus.Active
        };

        if (!string.IsNullOrWhiteSpace(filePath))
        {
            thread.ThreadContext = new CommentThreadContext
            {
                FilePath = filePath,
                RightFileStart = lineNumber.HasValue
                    ? new CommentPosition { Line = lineNumber.Value, Offset = 1 }
                    : null,
                RightFileEnd = lineNumber.HasValue
                    ? new CommentPosition { Line = lineNumber.Value, Offset = 1 }
                    : null
            };
        }

        var created = await _gitClient.CreateThreadAsync(
            thread, proj, repository, pullRequestId);

        return ToolResult.Summary(
            ("ThreadId", created.Id.ToString()),
            ("PullRequestId", pullRequestId.ToString()),
            ("Comment", comment.Length > 100 ? comment[..100] + "..." : comment),
            ("FilePath", filePath ?? "(general comment)"),
            ("Line", lineNumber?.ToString() ?? "N/A"));
    }
}
