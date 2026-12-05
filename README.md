# Harness

A local workspace for planning software changes and supervising cloud coding tasks across repositories.

## Development

Start with [the engineering guide](docs/README.md). Work on a focused branch and open a draft pull request. Keep personal and employer credentials and project data separate.

## Quick start

With Docker Desktop running, use PowerShell from this directory.

```powershell
if (!(Test-Path .env)) { "HARNESS_DB_PASSWORD=$([guid]::NewGuid().ToString('N'))" | Set-Content .env -Encoding ascii }
docker compose up -d --build --wait
```

Open [the local workspace](http://127.0.0.1:5187). Register a repository and goal or check the local Copilot SDK runtime. No cloud tasks are created. See [current scope](docs/roadmap.md) and [architecture](docs/architecture.md) before extending it.
