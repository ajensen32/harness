# Architecture review

## What runs today

Harness is a single-user application. A React and Vite client calls a .NET 10 Minimal API on the same origin. PostgreSQL 17 persists normalized GitHub repository names and goals. Registration records local intent. The optional GitHub selector uses GitHub CLI or Git Credential Manager for github.com. Manual registrations remain unverified. Local discovery reads Git metadata and supports explicit folders. No credentials are stored in the registry. The Runtime dialog can verify a local Copilot SDK process.

```text
React area → Web endpoint → Mediator → validator → application handler
                                                   ├─ Domain
                                                   └─ application interface
                                                      ├─ Persistence → EF Core → PostgreSQL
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

The source-generated Mediator runs validation before the scoped handler. Invalid transport input returns 400. The domain normalizes the repository and guards its invariants. The database unique index arbitrates simultaneous registrations. Only a violation of that index becomes a 409. The UI displays a conflict without losing the draft. Queries use the same pipeline and untracked database reads.

## Hosting decision

Use Compose for one web container and one persistent PostgreSQL volume. Both ports bind to loopback. Host filtering and browser request checks reduce cross-origin exposure. Local processes can still call the API. Do not expose it to a network. No account login, cloud write access or credential mounts exist.

Defer Aspire while Compose and Vite cover startup and development. Revisit an optional AppHost for service discovery and tracing when independent workers or supporting services exist. Keep Compose as a supported runtime. Startup migration assumes one local process. Revisit migration ownership before multiple writers.

## AI boundary

Use Microsoft Copilot SDK v2 for common agent sessions where its capabilities fit. The current app performs a real unauthenticated SDK transport check with a nonce, a timeout and one active process. This check is independent of model access.

The earlier standalone experiment used a one-prompt localhost bridge to the host Codex CLI. It dropped extra SDK context and tools. It is unsuitable for general agent orchestration. Docker also has no implicit access to host credentials. Before adding chat, test tools, history, cancellation and secure credential routing separately. Never mount a user's entire home directory.

GitHub cloud sessions require a GitHub user with the right entitlement and organization policy. Codex Cloud needs a separate adapter for personal cloud execution. The installed CLI can submit and inspect tasks without adding another .NET SDK. Both should consume one approved work specification and return explicit capabilities. Never silently send a work repository to a personal provider.

See [Microsoft cloud sessions](https://github.com/microsoft/copilot-sdk/blob/main/docs/features/cloud-sessions.md), [GitHub agent tasks](https://docs.github.com/en/rest/agent-tasks/agent-tasks) and [Codex CLI](https://learn.chatgpt.com/docs/cli/reference).
