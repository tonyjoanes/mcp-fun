using System.ComponentModel;
using McpFun.Shared.Configuration;
using McpFun.Shared.Models;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using Octokit;

namespace McpFun.GitHub.Tools;

[McpServerToolType]
public sealed class IssueTools
{
    private readonly IGitHubClient _github;
    private readonly GitHubSettings _settings;

    public IssueTools(IGitHubClient github, IOptions<GitHubSettings> settings)
    {
        _github = github;
        _settings = settings.Value;
    }

    [McpServerTool(Name = "create_issue"), Description(
        "Create a new issue in a GitHub repository.")]
    public async Task<string> CreateIssue(
        [Description("Repository name")] string repo,
        [Description("Issue title")] string title,
        [Description("Issue body/description (Markdown supported)")] string? body = null,
        [Description("Comma-separated label names to apply")] string? labels = null,
        [Description("Comma-separated usernames to assign")] string? assignees = null,
        [Description("Repository owner (uses default if not specified)")] string? owner = null)
    {
        var repoOwner = owner ?? _settings.DefaultOwner;

        var newIssue = new NewIssue(title)
        {
            Body = body
        };

        if (!string.IsNullOrWhiteSpace(labels))
        {
            foreach (var label in labels.Split(',', StringSplitOptions.TrimEntries))
                newIssue.Labels.Add(label);
        }

        if (!string.IsNullOrWhiteSpace(assignees))
        {
            foreach (var assignee in assignees.Split(',', StringSplitOptions.TrimEntries))
                newIssue.Assignees.Add(assignee);
        }

        var issue = await _github.Issue.Create(repoOwner, repo, newIssue);

        return ToolResult.Summary(
            ("Number", $"#{issue.Number}"),
            ("Title", issue.Title),
            ("State", issue.State.StringValue),
            ("Url", issue.HtmlUrl),
            ("Labels", string.Join(", ", issue.Labels.Select(l => l.Name))));
    }

    [McpServerTool(Name = "list_issues"), Description(
        "List issues in a GitHub repository with optional filters.")]
    public async Task<string> ListIssues(
        [Description("Repository name")] string repo,
        [Description("Issue state: open, closed, all (default: open)")] string state = "open",
        [Description("Filter by label name")] string? labels = null,
        [Description("Filter by assignee username")] string? assignee = null,
        [Description("Repository owner (uses default if not specified)")] string? owner = null)
    {
        var repoOwner = owner ?? _settings.DefaultOwner;

        var request = new RepositoryIssueRequest
        {
            State = state.ToLowerInvariant() switch
            {
                "closed" => ItemStateFilter.Closed,
                "all" => ItemStateFilter.All,
                _ => ItemStateFilter.Open
            }
        };

        if (!string.IsNullOrWhiteSpace(labels))
        {
            foreach (var label in labels.Split(',', StringSplitOptions.TrimEntries))
                request.Labels.Add(label);
        }

        if (!string.IsNullOrWhiteSpace(assignee))
            request.Assignee = assignee;

        var issues = await _github.Issue.GetAllForRepository(repoOwner, repo, request);

        // Filter out pull requests (GitHub API returns PRs as issues too)
        var issuesOnly = issues.Where(i => i.PullRequest == null).Take(20);

        var results = issuesOnly.Select(i => new
        {
            Number = i.Number,
            Title = i.Title,
            State = i.State.StringValue,
            Author = i.User?.Login ?? "unknown",
            Labels = string.Join(", ", i.Labels.Select(l => l.Name)),
            Assignees = string.Join(", ", i.Assignees.Select(a => a.Login)),
            Created = i.CreatedAt.ToString("yyyy-MM-dd"),
            Comments = i.Comments
        });

        return ToolResult.ToJson(results);
    }

    [McpServerTool(Name = "update_issue"), Description(
        "Update an existing GitHub issue (title, body, state, labels).")]
    public async Task<string> UpdateIssue(
        [Description("Repository name")] string repo,
        [Description("Issue number")] int issueNumber,
        [Description("New title (leave empty to keep current)")] string? title = null,
        [Description("New body/description")] string? body = null,
        [Description("New state: open, closed")] string? state = null,
        [Description("Comma-separated label names (replaces existing)")] string? labels = null,
        [Description("Repository owner (uses default if not specified)")] string? owner = null)
    {
        var repoOwner = owner ?? _settings.DefaultOwner;

        var update = new IssueUpdate();

        if (!string.IsNullOrWhiteSpace(title))
            update.Title = title;

        if (body != null)
            update.Body = body;

        if (!string.IsNullOrWhiteSpace(state))
        {
            update.State = state.ToLowerInvariant() switch
            {
                "closed" => ItemState.Closed,
                _ => ItemState.Open
            };
        }

        if (!string.IsNullOrWhiteSpace(labels))
        {
            update.ClearLabels();
            foreach (var label in labels.Split(',', StringSplitOptions.TrimEntries))
                update.AddLabel(label);
        }

        var issue = await _github.Issue.Update(repoOwner, repo, issueNumber, update);

        return ToolResult.Summary(
            ("Number", $"#{issue.Number}"),
            ("Title", issue.Title),
            ("State", issue.State.StringValue),
            ("Updated", "true"));
    }
}
