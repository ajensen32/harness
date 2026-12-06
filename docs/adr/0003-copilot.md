# ADR 0003 · Copilot sessions and durable cloud delivery

Accepted. Use Microsoft.Copilot.SDK v2 in C# for desktop model discovery, project discussion, planning and review. Supported model families are explicitly restricted. Never silently select a substitute on denial. A GitHub-managed service can have internal behavior outside this application's control.

Use one [GitHub Copilot task API](https://docs.github.com/en/rest/agent-tasks/agent-tasks) creation route for implementation. It accepts a model, branch and PR request in one operation and supplies a durable task ID. The API is in preview. SDK cloud reservation and worker readiness are separate events, so avoid a second creation route. Revisit the adapter if the SDK exposes a demonstrably equivalent durable task contract.

The model proposes work. C# validates structure, revisions, dependencies, repository scope, credentials and evidence. A crash after sending a request but before saving the response cannot guarantee exactly-once delivery. Fail closed and reconcile instead of issuing a second creation request. Never treat a returned branch name as proof of a tested commit. Check current PR head, base, changed paths, patch availability and observed CI.

Personal and corporate identities require separate trusted workspaces. The GitHub REST account must match the intended account. Never copy desktop tools or credentials into a cloud prompt. Constrain the repository using GitHub policy and branch protection. Human approval is the default. [ADR 0006](0006-delegated-workflow.md) adds explicit, revocable project delegation for scoped draft delivery and verified integration.
