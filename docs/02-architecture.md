# Architecture

## Solution Overview

This demo project contains **two MCP servers** and a **test client**, all built in C# with
.NET 8. Each MCP server exposes tools, resources, and prompts for a specific platform.

```mermaid
graph TB
    subgraph "MCP Hosts (AI Applications)"
        CD[Claude Desktop]
        VS[VS Code + Copilot]
        CU[Custom Client<br/>McpFun.Client]
    end

    subgraph "MCP Servers (This Project)"
        subgraph "McpFun.AzureDevOps"
            AT[Work Item Tools]
            AP[Pull Request Tools]
            AX[Pipeline Tools]
            AR[Resources]
            APR[Prompts]
        end

        subgraph "McpFun.GitHub"
            GT[Issue Tools]
            GP[Pull Request Tools]
            GX[Workflow Tools]
            GR[Resources]
            GPR[Prompts]
        end
    end

    subgraph "External Services"
        ADO[Azure DevOps<br/>REST API]
        GH[GitHub<br/>REST API]
    end

    CD <-->|MCP/Stdio| AT
    CD <-->|MCP/Stdio| GT
    VS <-->|MCP/Stdio| AT
    CU <-->|MCP/Stdio| AT
    CU <-->|MCP/Stdio| GT

    AT --> ADO
    AP --> ADO
    AX --> ADO
    GT --> GH
    GP --> GH
    GX --> GH

    style CD fill:#6c5ce7,color:#fff
    style VS fill:#6c5ce7,color:#fff
    style CU fill:#6c5ce7,color:#fff
    style ADO fill:#0078d4,color:#fff
    style GH fill:#333,color:#fff
```

## Project Structure

```
mcp-fun/
├── README.md                           # Project overview and quick start
├── docs/
│   ├── 01-what-is-mcp.md             # MCP fundamentals (you are here)
│   ├── 02-architecture.md            # This file
│   ├── 03-azure-devops-guide.md      # Azure DevOps setup & config
│   ├── 04-github-guide.md            # GitHub setup & config
│   └── 05-use-cases.md               # Walkthrough scenarios
├── src/
│   ├── McpFun.sln                     # .NET Solution
│   ├── McpFun.Shared/                 # Shared models and utilities
│   │   ├── Models/                    # Common data models
│   │   └── Extensions/               # Helper extension methods
│   ├── McpFun.AzureDevOps/           # Azure DevOps MCP Server
│   │   ├── Program.cs                # Entry point + DI setup
│   │   ├── Tools/                    # MCP tool implementations
│   │   │   ├── WorkItemTools.cs      # Create/query/update work items
│   │   │   ├── PullRequestTools.cs   # PR management
│   │   │   └── PipelineTools.cs      # Pipeline/build operations
│   │   └── appsettings.json          # Configuration
│   ├── McpFun.GitHub/                 # GitHub MCP Server
│   │   ├── Program.cs
│   │   ├── Tools/
│   │   │   ├── IssueTools.cs         # Issue management
│   │   │   ├── PullRequestTools.cs   # PR management
│   │   │   └── WorkflowTools.cs      # GitHub Actions operations
│   │   └── appsettings.json
│   └── McpFun.Client/                 # Demo MCP Client
│       └── Program.cs                # Connects to servers, invokes tools
```

## How The Pieces Fit Together

### Request Flow (End to End)

Here's what happens when a user asks an AI to "create a bug in Azure DevOps":

```mermaid
sequenceDiagram
    actor User
    participant Host as Claude Desktop<br/>(MCP Host)
    participant Client as MCP Client<br/>(Built into Host)
    participant Server as McpFun.AzureDevOps<br/>(MCP Server)
    participant API as Azure DevOps<br/>REST API

    Note over Host,Server: Server already running (launched at startup)

    User->>Host: "Create a bug for the<br/>broken login page"

    Note over Host: AI reasons about the request<br/>and decides to call a tool

    Host->>Client: Use tool: create_work_item
    Client->>Server: JSON-RPC: tools/call<br/>{"name": "create_work_item",<br/>"arguments": {"title": "Login page broken", "type": "Bug"}}

    Server->>API: POST /_apis/wit/workitems/$Bug
    API-->>Server: 200 OK - Work Item #5678

    Server-->>Client: {"content": [{"text": "Created Bug #5678"}]}
    Client-->>Host: Tool result
    Host-->>User: "I've created Bug #5678:<br/>Login page broken"
```

### Startup and Discovery

When an MCP host (like Claude Desktop) starts, it launches the MCP server as a subprocess
and discovers what it can do:

```mermaid
sequenceDiagram
    participant Host as Claude Desktop
    participant Server as McpFun.AzureDevOps

    Host->>Server: Launch process (stdio)
    Host->>Server: initialize
    Server-->>Host: Server info + capabilities

    Host->>Server: tools/list
    Server-->>Host: 9 tools available:<br/>create_work_item, query_work_items,<br/>get_pull_requests, trigger_pipeline...

    Host->>Server: resources/list
    Server-->>Host: 3 resources available:<br/>projects, recent_builds...

    Host->>Server: prompts/list
    Server-->>Host: 3 prompts available:<br/>triage_bug, review_pr, sprint_summary

    Note over Host: AI now knows all available<br/>capabilities and can use them
```

## Technology Stack

```mermaid
graph LR
    subgraph "Runtime"
        NET[.NET 8 LTS]
    end

    subgraph "MCP SDK"
        SDK[ModelContextProtocol<br/>NuGet Package]
    end

    subgraph "Platform SDKs"
        VSTS[Microsoft.TeamFoundation<br/>Server.Client]
        OCT[Octokit<br/>GitHub SDK]
    end

    subgraph "Hosting"
        HOST[Microsoft.Extensions<br/>.Hosting]
        DI[Dependency<br/>Injection]
        LOG[Logging +<br/>Configuration]
    end

    NET --> SDK
    NET --> VSTS
    NET --> OCT
    NET --> HOST
    HOST --> DI
    HOST --> LOG

    style NET fill:#512bd4,color:#fff
    style SDK fill:#00b894,color:#fff
    style VSTS fill:#0078d4,color:#fff
    style OCT fill:#333,color:#fff
```

| Component | Package | Purpose |
|-----------|---------|---------|
| MCP SDK | `ModelContextProtocol` | MCP server/client implementation |
| .NET Generic Host | `Microsoft.Extensions.Hosting` | App lifecycle, DI, config, logging |
| Azure DevOps SDK | `Microsoft.TeamFoundationServer.Client` | Azure DevOps REST API client |
| GitHub SDK | `Octokit` | GitHub REST API client |

## Configuration

Both servers use standard .NET configuration (appsettings.json + environment variables):

```mermaid
graph TB
    subgraph "Configuration Sources (Priority Order)"
        ENV[Environment Variables<br/>Highest priority]
        SEC[User Secrets<br/>Development only]
        APP[appsettings.json<br/>Default values]
    end

    subgraph "Required Settings"
        ADO_ORG[AzureDevOps:Organisation]
        ADO_PAT[AzureDevOps:PersonalAccessToken]
        ADO_PRJ[AzureDevOps:DefaultProject]
        GH_TOK[GitHub:PersonalAccessToken]
        GH_OWN[GitHub:DefaultOwner]
    end

    ENV --> ADO_ORG
    ENV --> ADO_PAT
    ENV --> GH_TOK
    SEC --> ADO_PAT
    SEC --> GH_TOK
    APP --> ADO_ORG
    APP --> ADO_PRJ
    APP --> GH_OWN

    style ENV fill:#e17055,color:#fff
    style SEC fill:#fdcb6e,color:#333
    style APP fill:#00b894,color:#fff
```

> **Security Note:** Never commit PATs or tokens to source control. Use environment
> variables or .NET User Secrets for sensitive values.

## Next Steps

- [Azure DevOps Guide](03-azure-devops-guide.md) - Set up and configure the Azure DevOps server
- [GitHub Guide](04-github-guide.md) - Set up and configure the GitHub server
- [Use Cases](05-use-cases.md) - Walk through real scenarios
