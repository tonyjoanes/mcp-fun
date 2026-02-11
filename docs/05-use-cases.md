# Use Cases and Walkthroughs

This document walks through real-world scenarios showing how MCP bridges AI assistants
with your development tools.

## Use Case 1: Work Item / Issue Management

### Scenario: Triage a Bug Report

A user reports a login issue. You ask the AI to create and categorise it.

```mermaid
sequenceDiagram
    actor Dev as Developer
    participant AI as Claude (with MCP)
    participant ADO as Azure DevOps MCP
    participant GH as GitHub MCP

    Dev->>AI: "Users are reporting the login page<br/>crashes on Safari. Create a P1 bug<br/>and a GitHub issue to track it."

    Note over AI: AI decides to call tools<br/>on both MCP servers

    par Azure DevOps
        AI->>ADO: create_work_item<br/>type=Bug, title="Login crash on Safari"<br/>priority=1
        ADO-->>AI: Created Bug #2001
    and GitHub
        AI->>GH: create_issue<br/>title="Login crash on Safari"<br/>labels=["bug","P1"]
        GH-->>AI: Created Issue #145
    end

    AI-->>Dev: "Done! Created:<br/>- Azure DevOps Bug #2001<br/>- GitHub Issue #145<br/>Both tagged as P1 priority"
```

### What You'd Say to the AI

> "Users report the login page crashes on Safari. Create a P1 bug in Azure DevOps
> assigned to the frontend team, and a GitHub issue with bug and P1 labels."

### Behind the Scenes

The AI:
1. Parses your natural language request
2. Identifies it needs `create_work_item` (Azure DevOps) and `create_issue` (GitHub)
3. Fills in the parameters from your description
4. Calls both tools (potentially in parallel)
5. Reports back with the created item IDs

---

## Use Case 2: Code Review Assistance

### Scenario: AI-Assisted PR Review

You have a pull request and want the AI to review the changes.

```mermaid
sequenceDiagram
    actor Dev as Developer
    participant AI as Claude (with MCP)
    participant GH as GitHub MCP

    Dev->>AI: "Review PR #42 in the<br/>api-service repo"

    AI->>GH: get_pull_request_diff<br/>repo=api-service, pullNumber=42
    GH-->>AI: Diff content (changed files)

    AI->>GH: list_pull_requests<br/>repo=api-service (to get PR description)
    GH-->>AI: PR #42 details + description

    Note over AI: AI analyses the diff:<br/>- Code quality<br/>- Potential bugs<br/>- Security issues<br/>- Test coverage

    AI-->>Dev: "Here's my review of PR #42:<br/><br/>1. SQL injection risk in UserService.cs:45<br/>2. Missing null check in OrderController.cs:112<br/>3. Good: Added unit tests for new endpoint<br/><br/>Want me to add these as review comments?"

    Dev->>AI: "Yes, add them as comments"

    AI->>GH: create_pr_review_comment<br/>path=UserService.cs, line=45<br/>body="Potential SQL injection..."
    AI->>GH: create_pr_review_comment<br/>path=OrderController.cs, line=112<br/>body="Missing null check..."
    GH-->>AI: Comments added

    AI-->>Dev: "Added 2 review comments to PR #42"
```

### Azure DevOps Variant

The same flow works with Azure DevOps PRs:

```mermaid
sequenceDiagram
    actor Dev as Developer
    participant AI as Claude (with MCP)
    participant ADO as Azure DevOps MCP

    Dev->>AI: "Review PR #7 in the<br/>backend repo"

    AI->>ADO: get_pull_request_details<br/>repository=backend, pullRequestId=7
    ADO-->>AI: PR details + diff

    Note over AI: AI analyses changes

    AI->>ADO: add_pr_comment<br/>pullRequestId=7<br/>comment="Found potential issue..."<br/>filePath=src/Api/Startup.cs<br/>lineNumber=34
    ADO-->>AI: Comment added

    AI-->>Dev: "Review complete. Added<br/>comments to PR #7."
```

---

## Use Case 3: Pipeline / CI-CD Visibility

### Scenario: Check Build Status and Troubleshoot Failures

Your deployment failed. Ask the AI what happened.

```mermaid
sequenceDiagram
    actor Dev as Developer
    participant AI as Claude (with MCP)
    participant ADO as Azure DevOps MCP

    Dev->>AI: "Why did the latest build fail<br/>on the main pipeline?"

    AI->>ADO: list_pipelines
    ADO-->>AI: Pipeline list (finds main pipeline ID)

    AI->>ADO: get_build_status<br/>pipelineId=12, count=5
    ADO-->>AI: Last 5 builds:<br/>#501 Failed, #500 OK, #499 OK...

    Note over AI: AI identifies build #501 failed<br/>and analyses the error info

    AI-->>Dev: "Build #501 failed 20 minutes ago.<br/><br/>Failure: Unit test 'OrderServiceTests<br/>.CalculateTotal_WithDiscount' failed.<br/>Expected: 90.00, Actual: 89.99<br/><br/>This looks like a floating-point<br/>rounding issue in the discount<br/>calculation. Want me to create<br/>a bug for this?"

    Dev->>AI: "Yes, and trigger a new build<br/>on the fix/discount-calc branch"

    par Create Bug
        AI->>ADO: create_work_item<br/>type=Bug, title="Floating-point rounding<br/>in discount calculation"
        ADO-->>AI: Created Bug #2050
    and Trigger Build
        AI->>ADO: trigger_pipeline<br/>pipelineId=12, branch=fix/discount-calc
        ADO-->>AI: Build #502 queued
    end

    AI-->>Dev: "Created Bug #2050 and<br/>queued Build #502 on<br/>fix/discount-calc branch"
```

### GitHub Actions Variant

```mermaid
sequenceDiagram
    actor Dev as Developer
    participant AI as Claude (with MCP)
    participant GH as GitHub MCP

    Dev->>AI: "Show me the status of<br/>CI workflows for the api repo"

    AI->>GH: list_workflows<br/>repo=api
    GH-->>AI: 3 workflows found

    AI->>GH: get_workflow_runs<br/>repo=api, workflowId=ci.yml
    GH-->>AI: Recent runs with statuses

    AI-->>Dev: "CI Workflows for 'api':<br/><br/>1. CI Build: Last 3 runs passed<br/>2. Deploy Staging: Failed 2hrs ago<br/>3. Nightly Tests: Running now<br/><br/>The staging deploy failure was<br/>due to a Docker build timeout."

    Dev->>AI: "Re-run the staging deploy"
    AI->>GH: trigger_workflow<br/>repo=api, workflowId=deploy-staging.yml<br/>ref=main
    GH-->>AI: Workflow dispatched

    AI-->>Dev: "Staging deploy workflow triggered on main"
```

---

## Use Case 4: Cross-Platform Workflows

### Scenario: Sync Work Across Azure DevOps and GitHub

Some teams use Azure DevOps for project management but GitHub for code. MCP lets the AI
bridge both:

```mermaid
graph LR
    subgraph "Conversation with AI"
        Q1["'What Azure DevOps work items<br/>are assigned to me?'"]
        Q2["'Create GitHub issues<br/>for the top 3 bugs'"]
        Q3["'Link the PRs back<br/>to the work items'"]
    end

    subgraph "AI Actions"
        A1[query_work_items<br/>on Azure DevOps]
        A2[create_issue x3<br/>on GitHub]
        A3[update_work_item x3<br/>on Azure DevOps]
    end

    Q1 --> A1
    Q2 --> A2
    Q3 --> A3

    style Q1 fill:#dfe6e9,color:#333
    style Q2 fill:#dfe6e9,color:#333
    style Q3 fill:#dfe6e9,color:#333
    style A1 fill:#0078d4,color:#fff
    style A2 fill:#333,color:#fff
    style A3 fill:#0078d4,color:#fff
```

---

## Use Case 5: Sprint Summary with Prompts

### Scenario: Generate a Sprint Report

Using the `sprint_summary` prompt template:

```mermaid
sequenceDiagram
    actor PM as Product Manager
    participant AI as Claude (with MCP)
    participant ADO as Azure DevOps MCP

    PM->>AI: "Give me a sprint summary<br/>for Sprint 24"

    Note over AI: AI uses the sprint_summary<br/>prompt template

    AI->>ADO: query_work_items<br/>"Sprint 24 completed items"
    ADO-->>AI: 15 completed items

    AI->>ADO: query_work_items<br/>"Sprint 24 active/remaining"
    ADO-->>AI: 3 items still in progress

    AI->>ADO: get_build_status<br/>for main pipeline
    ADO-->>AI: Build health data

    AI-->>PM: "Sprint 24 Summary:<br/><br/>Completed: 15 items (42 story points)<br/>Carried over: 3 items (8 points)<br/>Velocity: 42 pts (up from 38)<br/><br/>Highlights:<br/>- User auth redesign shipped<br/>- API performance improved 40%<br/><br/>Risks:<br/>- Payment integration delayed<br/>- 2 P1 bugs still open"
```

---

## Summary: What Each Tool Enables

```mermaid
mindmap
  root((MCP Demo<br/>Use Cases))
    Work Items
      Create bugs/tasks/stories
      Query and filter
      Update status
      Assign team members
    Code Review
      Read PR diffs
      Analyse code quality
      Post review comments
      Identify security issues
    CI/CD
      View pipeline status
      Diagnose failures
      Trigger new builds
      Monitor deployments
    Cross-Platform
      Sync ADO + GitHub
      Link work items to PRs
      Unified reporting
```
