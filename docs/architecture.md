# Architecture

Harness runs one same-origin React client and a .NET 10 loopback host under the desktop user. PostgreSQL 17 runs in Compose. Three hosted workers share one local database. Never expose this host on a network. The API has no application login and local processes can reach it. Use separate OS profiles and databases for unrelated security boundaries. Account checks protect agent dispatch, not access to local board data.

## Current workflow

Start at **Discussion**. Each message that starts a request gets its own progress record. The arrows show how work moves between components. The local host controls the transitions. Copilot runs on demand, including when the host starts a fresh SDK session on the desktop.

```mermaid
flowchart TD
    Chat["Discussion · one conversation per project"] --> Host["Desktop host · validate and route request"]
    Store[("Local PostgreSQL<br/>Project knowledge, decisions and history")] <--> Host
    Host --> Primary["Primary Copilot session<br/>Answer, investigate or plan"]
    Reads["Project files and skills<br/>Eligible tools and trusted MCP reads"] --> Primary
    Primary -->|Answer| Done["Completed request"]
    Primary -->|Needs input| Q["One question in Discussion and Inbox"]
    Q --> Decide["Developer or authorized proxy"]
    Decide -->|Answer or ask for clarification| Host
    Decide -->|Defer| Wait["Hold this request for the developer"]
    Primary -->|Propose changes| Plan["Work plan · versioned tasks<br/>Files, dependencies and tests"]
    Plan --> Gate["Developer or proxy approval<br/>Host checks authority, scope and base"]
    Gate -->|Eligible task| Cloud["GitHub Copilot cloud worker<br/>Approved brief for one repository"]
    Cloud --> PR["Draft PR · diff, head and CI"]
    PR --> Verify["Host verifies evidence"]
    PR --> Review["Independent Copilot review"]
    Verify --> Result["Developer or authorized proxy<br/>Review the result"]
    Review -->|Advice| Result
    Result -->|Request changes| Plan
    Result -->|Verified and accepted| Accepted["Accepted task"]
    Accepted -->|All required work complete| Done
    Accepted -->|Separate merge authority or manual merge| Integrated["Observed integration<br/>Unlock dependent tasks"]
    Done -.->|Manual or opt-in| Improver["Agents · separate Improver run"]
    Improver -->|Finding| Inbox["Inbox · confirm target for a new request"]
```

Read this as a map of the normal paths. A request can finish with an answer alone. One plan can produce several tasks. Each task passes through approval separately. A standalone draft has its own lifecycle. **Completed** on a conversation does not certify a PR, merge or deployment.

| Where to look | What it tells you |
|---|---|
| Discussion, Workflow and Inbox | The original request, observed activity, questions, answers and what is waiting. The project and global inboxes refer to the same decisions. |
| Work plan and Plans & files | Requirement coverage, task revisions, approved paths, dependencies, GitHub links, evidence and review. |
| Browser and screenshots | Optional local checks and visual evidence. The host verifies GitHub checks independently. |
| Agents and Inbox | Improver progress and outcomes. Apply fix starts ordinary work only after the developer confirms the destination. |

See [product decisions and worked examples](product-decisions.md) for the reasons behind these boundaries, [the walkthrough](workflow.md) for controls and [delivery status](roadmap.md) for limits. The [original proposal](workflow-plan.md) preserves earlier alternatives.

## Code boundaries

```text
React area → Minimal API → Mediator validation → application handler → domain rules
                                                    ↓ ports
                       Persistence (EF)    Workspace (Git and GitHub)    Ai (Copilot SDK)
```

[ADR 1](adr/0001-layout.md) defines assembly directions and operation files. [ADR 2](adr/0002-storage.md) explains project identity and concurrency. [ADR 3](adr/0003-copilot.md) records the execution and authorization boundary. [ADR 4](adr/0004-ui.md) covers UI and host settings. [ADR 5](adr/0005-live-chat.md) covers the live transcript, scoped tool events, mid-turn instructions and linked repositories.

[ADR 6](adr/0006-delegated-workflow.md) defines delegation, scoped decisions, local permissions and background reviews. [ADR 7](adr/0007-local-verification.md) defines optional integrations, reply recovery and the boundary between local checks and GitHub evidence.

## What generates each record

| Record | Producer |
| --- | --- |
| Original message, attachment names, steering notes | Host saves the submitted text and metadata. Attachment bytes are first-turn input only. |
| Project knowledge, repository links and standards | User settings, local skills, authorized reads and repository evidence |
| Requirements, recommendations, open questions and plans | Copilot proposes structured content. The host validates and assigns scope, revisions and source links. |
| Decision | Human or authorized proxy submits a validated answer. Shadow produces advice only. |
| Execution and verification | Worker timestamps, provider task and PR IDs, commit and path checks, CI and stored screenshots |
| Review and improvement reports | Independent Copilot calls interpret the recorded evidence. A report cannot set CI status. |

## Trace a plan

1. [Board](../client/src/delivery/Board.tsx) and [Composer](../client/src/delivery/Composer.tsx) collect a project ID, board version, automatic routing, model, identity and optional files. The [area API](../client/src/delivery/api.ts) uses a relative URL.
2. [Delivery endpoints](../src/Harness.Web/Delivery/DeliveryEndpoints.cs) dispatch through Mediator. Validation failures return HTTP 400. A version conflict returns 409. The browser keeps the draft.
3. [DiscussProject](../src/Harness.Application/Delivery/DiscussProject/DiscussProjectCommandHandler.cs) builds bounded recent context plus durable knowledge, decisions and applicable work. Each call creates a fresh [SDK session](../src/Harness.Infrastructure.Ai/AgentSessions.cs). Attachments are turn inputs. Harness records file names and the response. Provider-side session retention is separate.
4. [DeliveryBoard](../src/Harness.Domain/Delivery/DeliveryBoard.cs) checks the plan and dependencies. [DeliveryStore](../src/Harness.Infrastructure.Persistence/Delivery/DeliveryStore.cs) compares the board version and writes a JSONB document. A decision change invalidates pending drafts. An older running result cannot pass approval.
5. Approval checks GitHub identity, current default branch and commit. [DeliveryWorker](../src/Harness.Web/Delivery/DeliveryWorker.cs) selects due work. [ExecutionService](../src/Harness.Application/Delivery/ExecutionService.cs) persists the claim before a single [Copilot cloud task](../src/Harness.Infrastructure.Workspace/CloudTasks.cs) creation request. Restart resumes an identified task. A lost acknowledgment blocks for reconciliation.
6. GitHub supplies task state, branch and PR artifacts. Resolve the artifact database ID against the repository pull list, then inspect the actual PR. Acceptance rechecks the head. A missing CI result, changed base, path drift or truncated evidence blocks verification. Integration is separately observed. A separate integration step requires explicit Merge authority and an accepted, independently reviewed proxy task.

## Local data and operations

The database contains conversations, account labels, knowledge, decisions and evidence in plain text. Never put credentials into project content. Use trusted checkouts and authorized accounts. A running remote task may outlive the host. Monitoring, permissions, scheduled polling and new dispatch require the local process. Tool decisions expire in two minutes and are never replayed. Stop the host before changing databases or applying manual migrations.

A clone restores the code and repository skills. Local logins, user extensions and board history remain on their original machine. Separate users need separate local data. Revisit hosting, SSO, database tenancy and migration ownership before shared hosting.

## Questions and screenshots

[QuestionForms](../src/Harness.Application/Delivery/QuestionForms.cs) parses a bounded Copilot response. The primary emits a question form before continuing the request. A form creates no executable work. The domain validates choices against the stored question ID and saves answers through RecordDecision. Optional fields live in existing board JSON. A legacy question defaults to text.

The desktop [screenshot store](../src/Harness.Infrastructure.Workspace/ScreenshotStore.cs) serializes captures. It accepts a confirmed loopback URL or reads an approved HTML file from a recorded PR revision. A short-lived [Playwright process](../client/scripts/capture.mjs) uses a clean browser context. Static HTML uses an offline origin and a restrictive content policy. Capture metadata is part of the versioned history. Only a matching project history entry can retrieve the PNG. Screenshot availability is independent of CI and acceptance.
