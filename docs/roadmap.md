# Delivery status

Use [the walkthrough](workflow.md) for the current interaction model. Keep one local host and database per user.

## Ready for local evaluation

- Searchable local, GitHub and manual project registration. Discovery scans selected roots or an explicit path. No automatic clones.
- A durable project conversation, explicit decision history, dependency checks, revised plans and one approval per task. No local fleet of implementation agents.
- Scoped local worktrees, manual changes or signed-in agent execution, evidence, optional AI review and explicit human acceptance.
- GitHub repository discovery and pull request inspection with the desktop account. PR evidence includes at most 100 files and 100 check runs, with patches capped at 24,000 characters. Always check the full PR on GitHub.
- One-time Copilot tool prompts, a basic improvement inbox and counts of accepted, superseded and blocked work.
- Docker and native launch paths, automated architecture and behavior checks, and repository development skills.

## Requires provider validation

The personal Codex planning and local worktree flow has been exercised with a synthetic repository on Windows. GitHub reads have been tested separately. A Copilot transport challenge verifies SDK startup only. Cloud submission, cloud tool requests and automatic PR creation require an entitled test account, a suitable remote repository and organization policy. Codex Cloud additionally requires an environment ID. Exercise each path on an approved test repository before relying on it for work.

## Remaining limitations

- Local skills and MCP server names are an inventory. Tool availability varies with provider, host configuration and policy. Desktop-only plugins are not replicated to the cloud.
- The scheduler saves remote IDs. Copilot sessions currently wait for a result in the host process. Inspect an interrupted session manually before creating a revision.
- The Inbox groups repeated outcomes by worker and supplies suggested checks with supporting tasks. Automatic replay, model evaluation and trend analysis across projects are future work.
- No automatic merging, worktree cleanup, external deployment, background work while the host sleeps or employer access policy enforcement. Account selection remains the operator's responsibility.
