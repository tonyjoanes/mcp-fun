namespace McpFun.Shared.Configuration;

/// <summary>
/// Configuration settings for connecting to Azure DevOps.
/// </summary>
public sealed class AzureDevOpsSettings
{
    public const string SectionName = "AzureDevOps";

    /// <summary>
    /// The Azure DevOps organisation URL, e.g. "https://dev.azure.com/my-org".
    /// </summary>
    public string Organisation { get; set; } = string.Empty;

    /// <summary>
    /// Personal Access Token with appropriate scopes.
    /// </summary>
    public string PersonalAccessToken { get; set; } = string.Empty;

    /// <summary>
    /// Default project name used when a project is not explicitly specified.
    /// </summary>
    public string DefaultProject { get; set; } = string.Empty;
}
