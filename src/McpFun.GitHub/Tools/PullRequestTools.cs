using System.ComponentModel;
using System.Text;
using McpFun.Shared.Configuration;
using McpFun.Shared.Models;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using Octokit;

namespace McpFun.GitHub.Tools;

[McpServerToolType]
public sealed class PullRequestTools
{
    private readonly IGitHubClient _github;
    private readonly GitHubSettings _settings;

    public PullRequestTools(IGitHubClient github, IOptions<GitHubSettings> settings)
    {
        _github = github;
        _settings = settings.Value;
    }

    [McpServerTool(Name = "list_pull_requests"), Description(
        "List pull requests in a GitHub repository with optional filters.")]
    public async Task<string> ListPullRequests(
        [Description("Repository name")] string repo,
        [Description("PR state: open, closed, all (default: open)")] string state = "open",
        [Description("Filter by head branch (user:branch)")] string? head = null,
        [Description("Filter by base branch")] string? @base = null,
        [Description("Repository owner (uses default if not specified)")] string? owner = null)
    {
        var repoOwner = owner ?? _settings.DefaultOwner;

        var request = new PullRequestRequest
        {
            State = state.ToLowerInvariant() switch
            {
                "closed" => ItemStateFilter.Closed,
                "all" => ItemStateFilter.All,
                _ => ItemStateFilter.Open
            }
        };

        if (!string.IsNullOrWhiteSpace(head))
            request.Head = head;

        if (!string.IsNullOrWhiteSpace(@base))
            request.Base = @base;

        var pullRequests = await _github.PullRequest.GetAllForRepository(
            repoOwner, repo, request);

        var results = pullRequests.Take(20).Select(pr => new
        {
            Number = pr.Number,
            Title = pr.Title,
            State = pr.State.StringValue,
            Author = pr.User?.Login ?? "unknown",
            HeadBranch = pr.Head?.Ref,
            BaseBranch = pr.Base?.Ref,
            Created = pr.CreatedAt.ToString("yyyy-MM-dd"),
            IsDraft = pr.Draft,
            ReviewComments = pr.ReviewComments,
            Mergeable = pr.Mergeable
        });

        return ToolResult.ToJson(results);
    }

    [McpServerTool(Name = "get_pull_request_diff"), Description(
        "Get the diff/changes for a specific pull request. Useful for code review.")]
    public async Task<string> GetPullRequestDiff(
        [Description("Repository name")] string repo,
        [Description("Pull request number")] int pullNumber,
        [Description("Repository owner (uses default if not specified)")] string? owner = null)
    {
        var repoOwner = owner ?? _settings.DefaultOwner;

        var pr = await _github.PullRequest.Get(repoOwner, repo, pullNumber);
        var files = await _github.PullRequest.Files(repoOwner, repo, pullNumber);

        var sb = new StringBuilder();
        sb.AppendLine($"PR #{pr.Number}: {pr.Title}");
        sb.AppendLine($"Author: {pr.User?.Login}");
        sb.AppendLine($"Branch: {pr.Head?.Ref} -> {pr.Base?.Ref}");
        sb.AppendLine($"Description: {pr.Body ?? "(none)"}");
        sb.AppendLine($"Changed files: {files.Count}");
        sb.AppendLine($"Additions: +{pr.Additions}, Deletions: -{pr.Deletions}");
        sb.AppendLine();

        foreach (var file in files)
        {
            sb.AppendLine($"--- {file.FileName} ({file.Status}) +{file.Additions}/-{file.Deletions}");
            if (!string.IsNullOrWhiteSpace(file.Patch))
            {
                // Limit patch output to prevent overwhelming the AI context
                var patch = file.Patch.Length > 2000
                    ? file.Patch[..2000] + "\n... (truncated)"
                    : file.Patch;
                sb.AppendLine(patch);
            }
            sb.AppendLine();
        }

        return sb.ToString();
    }

    [McpServerTool(Name = "create_pr_review_comment"), Description(
        "Add a review comment to a specific file and line in a pull request.")]
    public async Task<string> CreatePrReviewComment(
        [Description("Repository name")] string repo,
        [Description("Pull request number")] int pullNumber,
        [Description("Comment body (Markdown supported)")] string body,
        [Description("File path relative to repo root")] string path,
        [Description("Line number in the diff to comment on")] int line,
        [Description("Repository owner (uses default if not specified)")] string? owner = null)
    {
        var repoOwner = owner ?? _settings.DefaultOwner;

        var pr = await _github.PullRequest.Get(repoOwner, repo, pullNumber);
        var commitId = pr.Head?.Sha
            ?? throw new InvalidOperationException("Could not determine head commit SHA.");

        var comment = new PullRequestReviewCommentCreate(body, commitId, path, line);

        var created = await _github.PullRequest.ReviewComment.Create(
            repoOwner, repo, pullNumber, comment);

        return ToolResult.Summary(
            ("CommentId", created.Id.ToString()),
            ("PullRequest", $"#{pullNumber}"),
            ("File", path),
            ("Line", line.ToString()),
            ("Body", body.Length > 100 ? body[..100] + "..." : body));
    }
}
