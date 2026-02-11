# GitHub MCP Server - Setup Guide

## Overview

The `McpFun.GitHub` project is an MCP server that exposes GitHub operations as tools for
any MCP-compatible AI assistant. It uses the **Octokit** library for GitHub API access.

```mermaid
graph LR
    AI[AI Assistant] <-->|MCP Protocol| S[McpFun.GitHub<br/>MCP Server]
    S <-->|REST API| GH[GitHub<br/>API]

    style AI fill:#6c5ce7,color:#fff
    style S fill:#00b894,color:#fff
    style GH fill:#333,color:#fff
```

## Prerequisites

1. **.NET 8 SDK** - [Download here](https://dotnet.microsoft.com/download/dotnet/8.0)
2. **GitHub account** - [Sign up](https://github.com)
3. **Personal Access Token (classic)** or **Fine-grained token** with these permissions:
   - `repo` - Full control of private repositories (classic)
   - Or for fine-grained: Issues (Read/Write), Pull Requests (Read/Write), Actions (Read)

## Creating a Personal Access Token

### Classic Token
1. Go to [GitHub Settings > Developer Settings > Personal Access Tokens > Tokens (classic)](https://github.com/settings/tokens)
2. Click **"Generate new token (classic)"**
3. Select scopes: `repo`, `workflow`
4. Click **Generate token** and copy it

### Fine-Grained Token (Recommended)
1. Go to [GitHub Settings > Developer Settings > Personal Access Tokens > Fine-grained tokens](https://github.com/settings/tokens?type=beta)
2. Click **"Generate new token"**
3. Set repository access (all repos or selected)
4. Under Permissions, enable:
   - **Issues**: Read and Write
   - **Pull requests**: Read and Write
   - **Actions**: Read-only
   - **Contents**: Read-only
5. Click **Generate token** and copy it

## Configuration

### Option 1: Environment Variables (Recommended)

```bash
export GITHUB__PERSONALACCESSTOKEN="ghp_your-token-here"
export GITHUB__DEFAULTOWNER="your-github-username-or-org"
```

### Option 2: .NET User Secrets

```bash
cd src/McpFun.GitHub
dotnet user-secrets init
dotnet user-secrets set "GitHub:PersonalAccessToken" "ghp_your-token-here"
dotnet user-secrets set "GitHub:DefaultOwner" "your-github-username-or-org"
```

## Building and Running

```bash
cd src/McpFun.GitHub
dotnet restore
dotnet build
dotnet run
```

## Available Tools

### Issue Management

| Tool | Description | Parameters |
|------|-------------|------------|
| `create_issue` | Create a new issue | `repo`, `title`, `body`, `labels`, `assignees` |
| `list_issues` | List issues with filters | `repo`, `state` (open/closed/all), `labels`, `assignee` |
| `update_issue` | Update an existing issue | `repo`, `issueNumber`, `title`, `body`, `state`, `labels` |

### Pull Request Operations

| Tool | Description | Parameters |
|------|-------------|------------|
| `list_pull_requests` | List PRs with filters | `repo`, `state` (open/closed/all), `head`, `base` |
| `get_pull_request_diff` | Get the diff for a PR | `repo`, `pullNumber` |
| `create_pr_review_comment` | Add a review comment | `repo`, `pullNumber`, `body`, `path`, `line` |

### GitHub Actions / Workflows

| Tool | Description | Parameters |
|------|-------------|------------|
| `list_workflows` | List available workflows | `repo` |
| `get_workflow_runs` | Get recent workflow runs | `repo`, `workflowId`, `status`, `branch` |
| `trigger_workflow` | Dispatch a workflow | `repo`, `workflowId`, `ref`, `inputs` |

## Connecting to Claude Desktop

Add to your Claude Desktop config file:

```json
{
  "mcpServers": {
    "github": {
      "command": "dotnet",
      "args": ["run", "--project", "/path/to/src/McpFun.GitHub"],
      "env": {
        "GITHUB__PERSONALACCESSTOKEN": "ghp_your-token-here",
        "GITHUB__DEFAULTOWNER": "your-username-or-org"
      }
    }
  }
}
```

## Using Both Servers Together

You can run both MCP servers simultaneously. Claude Desktop will discover and use tools
from both:

```json
{
  "mcpServers": {
    "azure-devops": {
      "command": "dotnet",
      "args": ["run", "--project", "/path/to/src/McpFun.AzureDevOps"],
      "env": {
        "AZUREDEVOPS__ORGANISATION": "https://dev.azure.com/your-org",
        "AZUREDEVOPS__PERSONALACCESSTOKEN": "your-ado-pat",
        "AZUREDEVOPS__DEFAULTPROJECT": "your-project"
      }
    },
    "github": {
      "command": "dotnet",
      "args": ["run", "--project", "/path/to/src/McpFun.GitHub"],
      "env": {
        "GITHUB__PERSONALACCESSTOKEN": "ghp_your-token",
        "GITHUB__DEFAULTOWNER": "your-username"
      }
    }
  }
}
```

```mermaid
graph TB
    CD[Claude Desktop] <-->|MCP| ADO[McpFun.AzureDevOps]
    CD <-->|MCP| GH[McpFun.GitHub]

    ADO <--> ADOAPI[Azure DevOps API]
    GH <--> GHAPI[GitHub API]

    CD -->|"Create a bug for<br/>the login issue AND<br/>create a GitHub issue<br/>to track it"| CD

    style CD fill:#6c5ce7,color:#fff
    style ADO fill:#0078d4,color:#fff
    style GH fill:#333,color:#fff
```

With both servers connected, you can ask the AI to work across platforms:
- *"Create a work item in Azure DevOps and a linked GitHub issue"*
- *"Check if the GitHub PR is merged and update the ADO work item"*
- *"Compare our GitHub Actions status with Azure Pipelines"*

## Troubleshooting

| Issue | Solution |
|-------|----------|
| "Bad credentials" | Token expired or incorrect - regenerate it |
| "Not Found" for private repos | Ensure token has `repo` scope |
| Rate limiting (403) | GitHub allows 5000 req/hour with a token |
| Workflow dispatch fails | Ensure the workflow has `workflow_dispatch` trigger |
