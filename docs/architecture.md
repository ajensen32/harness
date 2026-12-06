# Architecture review

## What runs today

Harness is a single-user, loopback-only application. React and Vite call a .NET 10 Minimal API on the same origin. PostgreSQL 17 stores projects and a versioned JSONB board for each project. The board owns discussion, decisions, task dependencies, approvals, execution checkpoints, review evidence and improvement suggestions. EF Core checks the board version on write. An outdated tab receives a conflict and must refresh.

```text
React area → Web endpoint → Mediator → validator → application handler
                                                   ├─ Domain
                                                   └─ application interface
                                                      ├─ Persistence → EF Core → PostgreSQL
                                                      ├─ Workspace → Git and GitHub REST
                                                      └─ Ai → Microsoft Copilot SDK v2
```

| Boundary | Owns | Direct project references |
| --- | --- | --- |
| Domain | Invariants, identities and state transitions | None |
| Application | Business areas, operations, ports, results and validation | Domain |
| Infrastructure.Persistence | EF context, migrations, SQL and storage adapters | Application |
| Infrastructure.Ai | Copilot SDK, provider protocols, process lifetime and model adapters | Application |
| Infrastructure.Workspace | Local Git, worktrees and GitHub HTTP access | Application |
| Web | HTTP transport, error mapping, composition and static delivery | Application and the infrastructure projects |
| client | Area screens, forms, accessibility and browser requests | HTTP contracts only |

Use stable business capabilities for area names. A screen may collect several areas. Moving a navigation link should not rename a use case. Add a directory with its first implementation.

## Trace a real change

```text
client/src/projects/Register.tsx
  → client/src/projects/api.ts
  → Harness.Web/Projects/ProjectEndpoints.cs
  → Harness.Application/Projects/RegisterProject/
      RegisterProjectCommand.cs
      RegisterProjectCommandHandler.cs
      RegisterProjectValidator.cs
  → Harness.Domain/Projects/Project.cs
  → Harness.Application/Projects/IProjectStore.cs
  → Harness.Infrastructure.Persistence/Projects/ProjectStore.cs
```

The MIT-licensed Mediator source generator requires no license key. The generated Mediator runs validation before the scoped handler. Invalid transport input returns 400. The domain normalizes the repository and guards its invariants. The database unique index arbitrates simultaneous registrations. Only a violation of that index becomes a 409. The UI displays a conflict without losing the draft. Queries use the same pipeline and untracked database reads.

## Hosting decision

Run the web host as the desktop user for local sign-ins, Git and filesystem access. The web UI and API can also run in a container without those host privileges. PostgreSQL runs in Compose in either mode. Use one host per database. Startup applies migrations. There is no application login. Loopback binding, host filtering and browser request checks reduce exposure, but other local processes can still reach the API.

Compose and Vite cover startup and hot reload. An Aspire AppHost would add another startup path for a single process and database. Reconsider it if workers become independent services.

## Delivery and recovery

A board distinguishes business decisions from recent conversation. Each planning call includes the goal, saved decisions, up to ten recent messages capped at 1,800 characters each, and the last twenty task titles and states. A generated plan must contain one to twelve valid items with backward-only dependencies. The domain rejects cycles, stale approvals and unmet prerequisites. Each implementation receives its own scope and acceptance criteria.

The hosted worker checks active boards every four seconds when idle. It awaits each implementation in turn. A Codex Cloud job can continue remotely while another job starts. The worker checks pending remote jobs about once per minute when available. It persists Running before creating a worktree or submitting a job and checkpoints returned IDs. A restart blocks interrupted Running items for human reconciliation. It does not replay an ambiguous submission. There is no exactly-once guarantee across a network failure.

Local worktrees use the approved commit and a new branch per task. Git checks for a changed base. Review can read a tracked diff or GitHub PR evidence. A matching Copilot PR URL triggers a GitHub read. Acceptance is a human record. No merge or integration happens in Harness. The Inbox evaluates state changes locally. It groups blocked or superseded tasks by worker and outcome, consumes each task ID once, and suggests a corrective check for recurring patterns. No periodic model call is needed.

## AI and identity

Microsoft.Copilot.SDK 2.0.8 is the only .NET AI SDK. Copilot sessions use the logged-in identity. Local file requests are scoped to the selected directory and write turns. Eligible shell, MCP and cloud file requests surface for a one-time decision. Requests expire in two minutes, stay in memory and cannot be replayed. Managed approvals and sandbox bypass requests are denied. The tool prompt covers only actions routed through the SDK permission callback.

Personal Codex uses a private loopback Responses endpoint bound to a random port for a single approved prompt. A random per-turn secret protects the endpoint. The SDK runs in empty mode with no SDK tools, and the signed-in Codex CLI performs the turn using its own tools, user configuration and sandbox. This adapter forwards the application prompt only. It does not translate general SDK sessions or provide a GitHub entitlement. Codex Cloud uses a separate experimental CLI command with an explicit environment ID. Providers never fail over automatically.

Local extension inventory reads skill and plugin directory names and MCP server names. Each native provider controls tool availability. Configuration or credentials are never copied between providers or to a cloud worker. Keep employer data and personal providers separate.

See [Microsoft cloud sessions](https://github.com/microsoft/copilot-sdk/blob/main/docs/features/cloud-sessions.md), [GitHub agent tasks](https://docs.github.com/en/rest/agent-tasks/agent-tasks) and [Codex CLI](https://developers.openai.com/codex/cli/).
