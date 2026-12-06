# Harness

A local workspace for clarifying software changes, keeping project decisions, approving small tasks and reviewing separate Git worktrees or cloud results.

## Start on Windows

Install .NET 10 SDK, Node 24, Git and Docker Desktop. Start Docker Desktop, then run this from the checkout.

```powershell
powershell.exe -NoProfile -File scripts/start.ps1
```

Open [Harness](http://127.0.0.1:5187) and follow the [first change walkthrough](docs/workflow.md). The web host runs under your desktop account and PostgreSQL runs in Docker. No provider key is required. Use only trusted repositories and sign-ins authorized for their data.

See [local development and full Docker mode](docs/development.md), [implementation status](docs/roadmap.md), [engineering guide](docs/README.md) and [component notices](docs/notices.md).
