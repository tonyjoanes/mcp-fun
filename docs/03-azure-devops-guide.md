# Azure DevOps MCP Server - Setup Guide

## Overview

The `McpFun.AzureDevOps` project is an MCP server that exposes Azure DevOps operations
as tools that any MCP-compatible AI assistant can use.

```mermaid
graph LR
    AI[AI Assistant] <-->|MCP Protocol| S[McpFun.AzureDevOps<br/>MCP Server]
    S <-->|REST API| ADO[Azure DevOps<br/>Services]

    style AI fill:#6c5ce7,color:#fff
    style S fill:#00b894,color:#fff
    style ADO fill:#0078d4,color:#fff
```

## Prerequisites

1. **.NET 8 SDK** - [Download here](https://dotnet.microsoft.com/download/dotnet/8.0)
2. **Azure DevOps account** - [Sign up free](https://dev.azure.com)
3. **Personal Access Token (PAT)** with these scopes:
   - `Work Items` - Read & Write
   - `Code` - Read & Write
   - `Build` - Read & Execute
   - `Release` - Read

## Creating a Personal Access Token

1. Go to `https://dev.azure.com/{your-org}/_usersSettings/tokens`
2. Click **"New Token"**
3. Give it a descriptive name (e.g., "MCP Demo")
4. Set expiration (recommend 90 days for demo)
5. Select the scopes listed above
6. Click **Create** and **copy the token immediately**

## Configuration

### Option 1: Environment Variables (Recommended for Production)

```bash
export AZUREDEVOPS__ORGANISATION="https://dev.azure.com/your-org"
export AZUREDEVOPS__PERSONALACCESSTOKEN="your-pat-here"
export AZUREDEVOPS__DEFAULTPROJECT="your-project"
```

### Option 2: .NET User Secrets (Recommended for Development)

```bash
cd src/McpFun.AzureDevOps
dotnet user-secrets init
dotnet user-secrets set "AzureDevOps:Organisation" "https://dev.azure.com/your-org"
dotnet user-secrets set "AzureDevOps:PersonalAccessToken" "your-pat-here"
dotnet user-secrets set "AzureDevOps:DefaultProject" "your-project"
```

### Option 3: appsettings.json (Non-sensitive values only)

The `appsettings.json` file ships with placeholder values. Only put non-secret config here:

```json
{
  "AzureDevOps": {
    "Organisation": "https://dev.azure.com/your-org",
    "DefaultProject": "your-project"
  }
}
```

## Building and Running

```bash
cd src/McpFun.AzureDevOps
dotnet restore
dotnet build
dotnet run
```

The server starts and listens on **stdio** (stdin/stdout), waiting for MCP messages.

## Available Tools

### Work Item Management

| Tool | Description | Parameters |
|------|-------------|------------|
| `create_work_item` | Create a new work item | `title`, `type` (Bug/Task/Story), `description`, `assignedTo`, `areaPath` |
| `query_work_items` | Search work items using WIQL | `query` (WIQL string) or `type`, `state`, `assignedTo` filters |
| `update_work_item` | Update an existing work item | `id`, `title`, `state`, `assignedTo`, `comment` |

### Pull Request Operations

| Tool | Description | Parameters |
|------|-------------|------------|
| `get_pull_requests` | List PRs with filters | `repository`, `status` (active/completed/abandoned), `createdBy` |
| `get_pull_request_details` | Get full PR details with diff | `repository`, `pullRequestId` |
| `add_pr_comment` | Add a comment to a PR | `repository`, `pullRequestId`, `comment`, `filePath`, `lineNumber` |

### Pipeline / CI-CD

| Tool | Description | Parameters |
|------|-------------|------------|
| `list_pipelines` | List build/release pipelines | `folder` (optional filter) |
| `get_build_status` | Get status of recent builds | `pipelineId`, `count` |
| `trigger_pipeline` | Queue a new pipeline run | `pipelineId`, `branch`, `parameters` |

## Connecting to Claude Desktop

Add to your Claude Desktop config file:

**macOS:** `~/Library/Application Support/Claude/claude_desktop_config.json`
**Windows:** `%APPDATA%\Claude\claude_desktop_config.json`

```json
{
  "mcpServers": {
    "azure-devops": {
      "command": "dotnet",
      "args": ["run", "--project", "/path/to/src/McpFun.AzureDevOps"],
      "env": {
        "AZUREDEVOPS__ORGANISATION": "https://dev.azure.com/your-org",
        "AZUREDEVOPS__PERSONALACCESSTOKEN": "your-pat-here",
        "AZUREDEVOPS__DEFAULTPROJECT": "your-project"
      }
    }
  }
}
```

## Connecting to VS Code (Claude Extension)

In your VS Code `settings.json`:

```json
{
  "claude.mcpServers": {
    "azure-devops": {
      "command": "dotnet",
      "args": ["run", "--project", "/path/to/src/McpFun.AzureDevOps"],
      "env": {
        "AZUREDEVOPS__ORGANISATION": "https://dev.azure.com/your-org",
        "AZUREDEVOPS__PERSONALACCESSTOKEN": "your-pat-here",
        "AZUREDEVOPS__DEFAULTPROJECT": "your-project"
      }
    }
  }
}
```

## How It Works Internally

```mermaid
graph TB
    subgraph "McpFun.AzureDevOps Process"
        P[Program.cs<br/>Host Builder] --> DI[DI Container]
        DI --> MCP[MCP Server<br/>Stdio Transport]
        DI --> VSTS[VssConnection<br/>Azure DevOps Client]

        MCP --> WI[WorkItemTools]
        MCP --> PR[PullRequestTools]
        MCP --> PL[PipelineTools]

        WI --> VSTS
        PR --> VSTS
        PL --> VSTS
    end

    subgraph "External"
        ADO[Azure DevOps API]
    end

    VSTS <--> ADO

    style P fill:#6c5ce7,color:#fff
    style MCP fill:#00b894,color:#fff
    style ADO fill:#0078d4,color:#fff
```

1. **Program.cs** sets up the .NET Generic Host with DI
2. The **MCP SDK** registers the stdio transport and discovers tools via attributes
3. **VssConnection** (Azure DevOps SDK) is registered as a singleton service
4. Each **tool class** receives the VssConnection via constructor injection
5. When the AI calls a tool, the MCP SDK routes to the correct method

## Troubleshooting

| Issue | Solution |
|-------|----------|
| "401 Unauthorized" | Check your PAT hasn't expired and has the correct scopes |
| "TF400813: Resource not available" | Verify organisation URL and project name |
| Tools not appearing in Claude | Check the claude_desktop_config.json path is correct |
| Server crashes on start | Run `dotnet run` manually to see error output |
