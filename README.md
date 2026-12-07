# Harness

A local workspace for clarifying software changes, keeping project decisions, approving small tasks and reviewing GitHub Copilot cloud changes.

New to the project? Start with the [current architecture diagram](docs/architecture.md#current-workflow) and [product decisions](docs/product-decisions.md). These explain the workflow, its limits and what carries over to another computer.

## Start on Windows

Install .NET 10 SDK, Node 24, Git and Docker Desktop. Start Docker Desktop, then run this from the checkout.

```powershell
powershell.exe -NoProfile -File scripts/start.ps1
```

Open [Harness](http://127.0.0.1:5187) and follow the [first change walkthrough](docs/workflow.md). The web host runs under your desktop account and PostgreSQL runs in Docker. Open Settings and sign in to GitHub Copilot. GitHub CLI or Git Credential Manager supplies repository access. No manual API key is needed. Cloud implementation requires an eligible paid account. Use only trusted repositories and sign-ins authorized for their data.

See [local development and full Docker mode](docs/development.md), [implementation status](docs/roadmap.md), [engineering guide](docs/README.md) and [component notices](docs/notices.md).
