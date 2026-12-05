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

## Run the complete workspace

Create the ignored .env file as above. Stop any host process already using port 5187 and run `docker compose up -d --build --wait`. Open http://127.0.0.1:5187. Use `docker compose down` to stop it while retaining the PostgreSQL volume. Keep the password stable for that volume. Changes to HARNESS_DB_PORT or HARNESS_PORT also require updating your local connection or browser URL.

For hot reload, run the API and database separately as above. Use Node 24 and run `npm --prefix client ci` and `npm --prefix client run dev` in another terminal. The development proxy targets the loopback API. The packaged app serves the built React files directly.

## Browser verification

From the root, install client dependencies, run `npm --prefix client exec -- playwright install chromium` and then `pwsh -File scripts/browser-test.ps1`. This creates an isolated Compose project on ports 15187 and 15438. It verifies a saved record with SQL and removes only the generated test stack. The production workspace stays separate.

The Runtime dialog starts a short-lived local Copilot SDK process and checks the response to a random challenge. It tests transport without any credentials. It says nothing about model access, repository permissions or cloud entitlement. Bind only to loopback. No application login is implemented.
