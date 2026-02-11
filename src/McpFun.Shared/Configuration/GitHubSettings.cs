namespace McpFun.Shared.Configuration;

/// <summary>
/// Configuration settings for connecting to GitHub.
/// </summary>
public sealed class GitHubSettings
{
    public const string SectionName = "GitHub";

    /// <summary>
    /// Personal Access Token (classic or fine-grained).
    /// </summary>
    public string PersonalAccessToken { get; set; } = string.Empty;

    /// <summary>
    /// Default repository owner (username or organisation) used when not explicitly specified.
    /// </summary>
    public string DefaultOwner { get; set; } = string.Empty;
}
