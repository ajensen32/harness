# Local development

Use .NET 10, Docker Compose and a random alphanumeric password in an ignored local .env file. Run from the repository root in PowerShell.

```powershell
if (!(Test-Path .env)) { "HARNESS_DB_PASSWORD=$([guid]::NewGuid().ToString('N'))" | Set-Content .env -Encoding ascii }
docker compose up -d --wait postgres
$pw = ((Get-Content .env | Where-Object { $_ -like 'HARNESS_DB_PASSWORD=*' }) -split '=',2)[1]
$env:ConnectionStrings__Harness = "Host=127.0.0.1;Port=55438;Database=harness;Username=postgres;Password=$pw"
$env:HARNESS_TEST_DB = $env:ConnectionStrings__Harness
dotnet tool restore
dotnet restore --locked-mode
dotnet test --no-restore
dotnet run --project src/Harness.Web --urls http://127.0.0.1:5187
```

Tests need a local PostgreSQL role with database creation permissions. Each suite creates and removes its own randomly named database. The local single-instance host applies EF migrations on startup. Inspect generated migrations before running them against any valued data. Keep the Docker volume when stopping the stack.

Register a repository with POST /api/projects using JSON containing repository (owner/name) and goal. GET /api/projects?search=owner reads the local registry. Registration does not contact GitHub.
