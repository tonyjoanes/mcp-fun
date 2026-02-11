# MCP Fun - Model Context Protocol Demo

A hands-on demo project for learning **MCP (Model Context Protocol)** - the open standard
that lets AI assistants talk to your dev tools. Built in **C# / .NET 8** with integrations
for both **Azure DevOps** and **GitHub**.

```mermaid
graph LR
    AI["AI Assistant<br/>(Claude, Copilot, etc.)"]

    AI <-->|MCP| ADO["Azure DevOps<br/>MCP Server"]
    AI <-->|MCP| GH["GitHub<br/>MCP Server"]

    ADO --> ADOAPI["Work Items<br/>Pull Requests<br/>Pipelines"]
    GH --> GHAPI["Issues<br/>Pull Requests<br/>Workflows"]

    style AI fill:#6c5ce7,color:#fff
    style ADO fill:#0078d4,color:#fff
    style GH fill:#333,color:#fff
    style ADOAPI fill:#74b9ff,color:#333
    style GHAPI fill:#636e72,color:#fff
```

## What is MCP?

**Model Context Protocol** is an open standard (created by Anthropic) that defines how AI
applications communicate with external tools and data sources. Think of it as **USB for
AI** - one universal protocol that connects any AI to any tool.

**Without MCP:** Every AI tool needs custom integrations for every service (M x N problem)
**With MCP:** Build one MCP server per service, every AI client can use it (M + N)

> New to MCP? Start with the [What is MCP?](docs/01-what-is-mcp.md) guide - it explains
> everything from scratch with diagrams.

## What's in This Project?

| Project | Description |
|---------|-------------|
| **McpFun.AzureDevOps** | MCP server exposing Azure DevOps work items, PRs, and pipelines |
| **McpFun.GitHub** | MCP server exposing GitHub issues, PRs, and Actions workflows |
| **McpFun.Client** | Interactive test client for calling MCP tools directly |
| **McpFun.Shared** | Shared configuration models and utilities |

### Tools Available

#### Azure DevOps Server (9 tools)
- `create_work_item` - Create bugs, tasks, stories
- `query_work_items` - Search with WIQL or filters
- `update_work_item` - Update fields, state, add comments
- `get_pull_requests` - List PRs with filters
- `get_pull_request_details` - Full PR details + diff
- `add_pr_comment` - Inline or general PR comments
- `list_pipelines` - Browse build definitions
- `get_build_status` - Recent build results
- `trigger_pipeline` - Queue a new build

#### GitHub Server (9 tools)
- `create_issue` - Create issues with labels
- `list_issues` - Filter by state, labels, assignee
- `update_issue` - Modify title, body, state, labels
- `list_pull_requests` - Filter by state, branch
- `get_pull_request_diff` - Full diff for code review
- `create_pr_review_comment` - Inline review comments
- `list_workflows` - Browse GitHub Actions workflows
- `get_workflow_runs` - Recent run statuses
- `trigger_workflow` - Dispatch a workflow run

## Quick Start

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- An Azure DevOps account and/or GitHub account
- A Personal Access Token (PAT) for your chosen platform

### 1. Clone and Build

```bash
git clone https://github.com/tonyjoanes/mcp-fun.git
cd mcp-fun/src
dotnet restore
dotnet build
```

### 2. Configure Credentials

**For Azure DevOps:**
```bash
cd McpFun.AzureDevOps
dotnet user-secrets init
dotnet user-secrets set "AzureDevOps:Organisation" "https://dev.azure.com/your-org"
dotnet user-secrets set "AzureDevOps:PersonalAccessToken" "your-pat"
dotnet user-secrets set "AzureDevOps:DefaultProject" "your-project"
```

**For GitHub:**
```bash
cd McpFun.GitHub
dotnet user-secrets init
dotnet user-secrets set "GitHub:PersonalAccessToken" "ghp_your-token"
dotnet user-secrets set "GitHub:DefaultOwner" "your-username"
```

### 3. Connect to Claude Desktop

Add to your `claude_desktop_config.json`:

```json
{
  "mcpServers": {
    "azure-devops": {
      "command": "dotnet",
      "args": ["run", "--project", "/full/path/to/src/McpFun.AzureDevOps"],
      "env": {
        "AZUREDEVOPS__ORGANISATION": "https://dev.azure.com/your-org",
        "AZUREDEVOPS__PERSONALACCESSTOKEN": "your-pat",
        "AZUREDEVOPS__DEFAULTPROJECT": "your-project"
      }
    },
    "github": {
      "command": "dotnet",
      "args": ["run", "--project", "/full/path/to/src/McpFun.GitHub"],
      "env": {
        "GITHUB__PERSONALACCESSTOKEN": "ghp_your-token",
        "GITHUB__DEFAULTOWNER": "your-username"
      }
    }
  }
}
```

### 4. Try It Out

Open Claude Desktop and try:
- *"List my open bugs in Azure DevOps"*
- *"Create a GitHub issue for the login page crash"*
- *"Show me the last 5 builds on the main pipeline"*
- *"Review PR #42 in the api-service repo"*

### 5. Test with the CLI Client

```bash
cd src/McpFun.Client
dotnet run -- dotnet run --project ../McpFun.GitHub
```

## How It Works

```mermaid
sequenceDiagram
    actor You
    participant Claude as Claude Desktop
    participant MCP as MCP Server<br/>(this project)
    participant API as Azure DevOps / GitHub

    You->>Claude: "Create a bug for the<br/>login page crash"
    Note over Claude: AI identifies the right tool<br/>and fills in parameters
    Claude->>MCP: tools/call: create_work_item<br/>title="Login page crash"<br/>type="Bug"
    MCP->>API: REST API call
    API-->>MCP: Created item #1234
    MCP-->>Claude: "Created Bug #1234"
    Claude-->>You: "I've created Bug #1234:<br/>Login page crash"
```

## Documentation

| Document | Description |
|----------|-------------|
| [What is MCP?](docs/01-what-is-mcp.md) | MCP fundamentals from scratch - start here |
| [Architecture](docs/02-architecture.md) | How this demo project is structured |
| [Azure DevOps Guide](docs/03-azure-devops-guide.md) | Setup, config, and usage for Azure DevOps |
| [GitHub Guide](docs/04-github-guide.md) | Setup, config, and usage for GitHub |
| [Use Cases](docs/05-use-cases.md) | Real-world scenario walkthroughs |

## Project Structure

```
mcp-fun/
├── README.md
├── docs/                              # Learning documentation
│   ├── 01-what-is-mcp.md
│   ├── 02-architecture.md
│   ├── 03-azure-devops-guide.md
│   ├── 04-github-guide.md
│   └── 05-use-cases.md
└── src/
    ├── McpFun.sln
    ├── McpFun.Shared/                 # Shared config + models
    ├── McpFun.AzureDevOps/            # Azure DevOps MCP Server
    │   ├── Program.cs
    │   └── Tools/
    │       ├── WorkItemTools.cs
    │       ├── PullRequestTools.cs
    │       └── PipelineTools.cs
    ├── McpFun.GitHub/                 # GitHub MCP Server
    │   ├── Program.cs
    │   └── Tools/
    │       ├── IssueTools.cs
    │       ├── PullRequestTools.cs
    │       └── WorkflowTools.cs
    └── McpFun.Client/                 # Test client
        └── Program.cs
```

## Technology Stack

- **.NET 8** - Runtime and SDK
- **ModelContextProtocol** - Official MCP C# SDK
- **Microsoft.TeamFoundationServer.Client** - Azure DevOps REST API
- **Octokit** - GitHub REST API
- **Microsoft.Extensions.Hosting** - App lifecycle and dependency injection

## Contributing

This is a learning/demo project. Feel free to fork and extend it with:
- Additional MCP tools (e.g., wiki, test plans, releases)
- HTTP transport support for shared server deployment
- MCP resources and prompts (templates for common workflows)
- Authentication via OAuth instead of PATs

## License

MIT
