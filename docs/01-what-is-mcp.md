# What is MCP? (Model Context Protocol)

## The Problem MCP Solves

Imagine you're using an AI assistant like Claude, ChatGPT, or Copilot. It's brilliant at
reasoning and generating text, but it's **isolated** - it can't see your Jira board, read
your Azure DevOps work items, check your CI pipeline status, or browse your GitHub PRs.

Every AI tool vendor ends up building their own bespoke integrations:

```mermaid
graph LR
    A[AI Tool A] -->|Custom Plugin| D[GitHub]
    A -->|Custom Plugin| E[Azure DevOps]
    A -->|Custom Plugin| F[Slack]
    B[AI Tool B] -->|Different Plugin| D
    B -->|Different Plugin| E
    B -->|Different Plugin| F
    C[AI Tool C] -->|Yet Another Plugin| D
    C -->|Yet Another Plugin| E
    C -->|Yet Another Plugin| F

    style A fill:#ff6b6b,color:#fff
    style B fill:#ff6b6b,color:#fff
    style C fill:#ff6b6b,color:#fff
    style D fill:#4ecdc4,color:#fff
    style E fill:#4ecdc4,color:#fff
    style F fill:#4ecdc4,color:#fff
```

This is the **M x N problem**: M AI tools each need N custom integrations = M x N total
connectors. It doesn't scale.

## MCP: The Universal Standard

MCP (Model Context Protocol) is an **open standard** created by Anthropic that defines how
AI applications communicate with external tools and data sources. Think of it like USB for
AI - a universal connector.

```mermaid
graph LR
    A[AI Tool A] -->|MCP| S1[MCP Server: GitHub]
    B[AI Tool B] -->|MCP| S1
    C[AI Tool C] -->|MCP| S1
    A -->|MCP| S2[MCP Server: Azure DevOps]
    B -->|MCP| S2
    C -->|MCP| S2
    A -->|MCP| S3[MCP Server: Slack]
    B -->|MCP| S3
    C -->|MCP| S3

    style A fill:#ff6b6b,color:#fff
    style B fill:#ff6b6b,color:#fff
    style C fill:#ff6b6b,color:#fff
    style S1 fill:#45b7d1,color:#fff
    style S2 fill:#45b7d1,color:#fff
    style S3 fill:#45b7d1,color:#fff
```

Now each tool/service only needs **one** MCP server, and every AI client can use it.
That's M + N connectors instead of M x N.

## Core Concepts

MCP uses a **client-server architecture** with three key primitives:

```mermaid
graph TB
    subgraph "AI Application (MCP Host)"
        H[Host Application<br/>e.g. Claude Desktop, VS Code]
        C1[MCP Client 1]
        C2[MCP Client 2]
        H --- C1
        H --- C2
    end

    subgraph "MCP Server A"
        T1[Tools]
        R1[Resources]
        P1[Prompts]
    end

    subgraph "MCP Server B"
        T2[Tools]
        R2[Resources]
        P2[Prompts]
    end

    C1 <-->|JSON-RPC| T1
    C1 <-->|JSON-RPC| R1
    C1 <-->|JSON-RPC| P1
    C2 <-->|JSON-RPC| T2
    C2 <-->|JSON-RPC| R2
    C2 <-->|JSON-RPC| P2

    style H fill:#6c5ce7,color:#fff
    style C1 fill:#a29bfe,color:#fff
    style C2 fill:#a29bfe,color:#fff
    style T1 fill:#00b894,color:#fff
    style R1 fill:#00cec9,color:#fff
    style P1 fill:#0984e3,color:#fff
    style T2 fill:#00b894,color:#fff
    style R2 fill:#00cec9,color:#fff
    style P2 fill:#0984e3,color:#fff
```

### 1. Tools (Actions the AI Can Take)

Tools are **functions** that the AI can call to perform actions. They're the most powerful
primitive - they let the AI *do things* in external systems.

**Examples:**
- `create_work_item` - Create a new bug in Azure DevOps
- `get_pull_request` - Fetch PR details from GitHub
- `trigger_pipeline` - Start a CI/CD build

```mermaid
sequenceDiagram
    participant User
    participant AI as AI Assistant
    participant MCP as MCP Server
    participant ADO as Azure DevOps

    User->>AI: "Create a bug for the login issue"
    AI->>MCP: Call tool: create_work_item
    MCP->>ADO: POST /wit/workitems
    ADO-->>MCP: Work item #1234 created
    MCP-->>AI: Result: Created bug #1234
    AI-->>User: "I've created bug #1234: Login issue"
```

### 2. Resources (Data the AI Can Read)

Resources provide **read-only data** to the AI. They're like files or API endpoints that
the AI can access for context.

**Examples:**
- `ado://project/repos` - List of repositories
- `github://org/repos` - Organisation's repositories
- `ado://project/pipelines/recent` - Recent pipeline runs

### 3. Prompts (Reusable Templates)

Prompts are **pre-built conversation templates** that guide the AI for specific tasks.
They help standardise how the AI interacts with your tools.

**Examples:**
- `review_pr` - A template that structures how the AI reviews a pull request
- `triage_bug` - A template for analysing and categorising bugs
- `summarise_sprint` - A template for sprint summary generation

## The Protocol: JSON-RPC 2.0

Under the hood, MCP uses **JSON-RPC 2.0** over one of several transport mechanisms:

```mermaid
graph TB
    subgraph "Transport Options"
        direction LR
        ST[Stdio Transport<br/>stdin/stdout]
        HT[HTTP Transport<br/>Streamable HTTP + SSE]
    end

    subgraph "Message Flow"
        direction TB
        REQ["Request<br/>{method, params, id}"]
        RES["Response<br/>{result, id}"]
        NOT["Notification<br/>{method, params}"]
    end

    ST --- REQ
    ST --- RES
    ST --- NOT
    HT --- REQ
    HT --- RES
    HT --- NOT

    style ST fill:#fd79a8,color:#fff
    style HT fill:#fd79a8,color:#fff
    style REQ fill:#6c5ce7,color:#fff
    style RES fill:#00b894,color:#fff
    style NOT fill:#fdcb6e,color:#333
```

| Transport | How It Works | Best For |
|-----------|-------------|----------|
| **Stdio** | Server runs as a subprocess, communicates via stdin/stdout | Desktop apps (Claude Desktop, VS Code) |
| **HTTP** | Server runs as a web service, uses HTTP + Server-Sent Events | Shared/remote servers, team environments |

## Connection Lifecycle

```mermaid
sequenceDiagram
    participant C as MCP Client
    participant S as MCP Server

    Note over C,S: 1. Initialisation
    C->>S: initialize (protocol version, capabilities)
    S-->>C: ServerInfo + capabilities
    C->>S: initialized (notification)

    Note over C,S: 2. Discovery
    C->>S: tools/list
    S-->>C: Available tools + schemas
    C->>S: resources/list
    S-->>C: Available resources
    C->>S: prompts/list
    S-->>C: Available prompts

    Note over C,S: 3. Operation
    C->>S: tools/call (tool_name, arguments)
    S-->>C: Tool result

    Note over C,S: 4. Shutdown
    C->>S: close
```

## Why This Matters

| Without MCP | With MCP |
|-------------|----------|
| Every AI app builds custom integrations | Build one MCP server, works everywhere |
| Tightly coupled to specific AI vendors | Vendor-agnostic, swap AI providers freely |
| Fragile, per-tool authentication | Standardised auth and capability negotiation |
| No discoverability | AI auto-discovers available tools at runtime |
| Inconsistent error handling | Standard JSON-RPC error format |

## Real-World Analogy

Think of MCP like a **restaurant**:

- **The Host (AI Application)** = The customer who wants food
- **The MCP Client** = The waiter who takes orders and brings food
- **The MCP Server** = The kitchen that prepares dishes
- **Tools** = Actions the kitchen can perform (grill, bake, fry)
- **Resources** = Ingredients and recipes the kitchen has available
- **Prompts** = Set menus / meal templates

The customer doesn't need to know how the kitchen works internally. They just order from
the menu (discovered tools), and the waiter (MCP client) handles communication.

## Next Steps

Now that you understand what MCP is, head to:
- [Architecture](02-architecture.md) - How our demo project is structured
- [Azure DevOps Guide](03-azure-devops-guide.md) - Setting up the Azure DevOps MCP server
- [GitHub Guide](04-github-guide.md) - Setting up the GitHub MCP server
- [Use Cases](05-use-cases.md) - Real-world scenarios and walkthroughs
