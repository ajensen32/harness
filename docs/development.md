# Local development

## Desktop mode

Run `powershell.exe -NoProfile -File scripts/start.ps1` from the repository root on Windows with Git, .NET 10 SDK, Node 24 and Docker Desktop installed. PowerShell 7 also works with `pwsh -File scripts/start.ps1`. The script creates a random local PostgreSQL password in the ignored .env file when needed. It starts PostgreSQL, installs locked dependencies, builds React and the host, stops the Compose web service and runs [the workspace](http://127.0.0.1:5187) under your account. Stop it with Ctrl+C in its terminal. Keep the database password stable for the lifetime of its volume.

- GitHub discovery and PR reads use GitHub CLI or Git Credential Manager for github.com. Verify the selected account when using multiple identities. Copilot uses its own logged-in session and requires access to the requested feature.
- Settings uses the local Copilot login. On Windows x64 the launcher installs a pinned GitHub CLI login helper for Copilot under the user's local application data if the command is missing. The separate GitHub CLI or Git Credential Manager identity must match the account used for cloud delivery. Never put provider tokens in .env.
- The worker checks its queue every four seconds and polls GitHub once per minute. Override these intervals with `Harness__Worker__TickSeconds` (1–60) and `Harness__Worker__PollSeconds` (15–3600). Invalid values prevent startup.
- The Windows picker uses the Explorer file dialog and opens a populated repos folder when available. Scans default to `~/repos` and `~/source/repos`, matching the repos name regardless of case. Set `Harness__Roots` in the launching shell for a custom search path list, separated by semicolons on Windows. Scan is bounded to four levels, 3,000 directories and 300 checkouts.
- The database contains project paths, discussion, decisions and code review evidence in plain text. Only run this on a trusted local machine. Provider calls transmit selected context. Do not put credentials in prompts or expose the host to the network.

Screenshots use the desktop launcher, Node and Playwright Chromium or Microsoft Edge. If neither browser is installed, run `npx playwright install chromium` from client after installing dependencies. The launcher sets `Harness__ClientRoot` to the trusted Harness client directory. Never point it at a project being reviewed. The container image omits the desktop capture helper.

PNG files are local to the current user under `%LOCALAPPDATA%/Harness/screenshots` on Windows. They may include sensitive information and remain until removed. Deleting a PNG leaves an unavailable image in the transcript. Source URLs and file names are saved in history. Avoid secrets in paths.

## Developer commands

Use PowerShell 7 for the verification scripts. Start with Docker Desktop running and no other web host on this database.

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

Register a repository with POST /api/projects using JSON containing repository (owner/name) and goal. GET /api/projects?search=owner reads the local registry. An optional name distinguishes separate applications using the same primary repository. For a planning-only project supply a name, a goal and an empty repository. Registration does not contact GitHub.

## Fully containerized mode

Docker can run the complete UI, API and database for isolated testing. Host account sessions, local paths, Git and tools are unavailable by default. Avoid using this mode on a database with active desktop tasks. Never mount an entire user profile into the image. Create the ignored .env file as above. Stop any host process already using port 5187 and run `docker compose up -d --build --wait`. Open http://127.0.0.1:5187. Use `docker compose down` to stop it while retaining the PostgreSQL volume. Keep the password stable for that volume. Changes to HARNESS_DB_PORT or HARNESS_PORT also require updating your local connection or browser URL.

For hot reload, run the API and database separately as above. Use Node 24 and run `npm --prefix client ci` and `npm --prefix client run dev` in another terminal. The development proxy targets the loopback API. The packaged app serves the built React files directly.

## Browser verification

From the root, install client dependencies, run `npm --prefix client exec -- playwright install chromium` and then `pwsh -File scripts/browser-test.ps1`. This creates an isolated Compose project on ports 15187 and 15438. It verifies a saved record with SQL and removes only the generated test stack. The production workspace stays separate.

The Settings runtime check starts a short-lived local Copilot SDK process and checks the response to a random challenge. It tests transport without any credentials. It says nothing about model access, repository permissions or cloud entitlement. Bind only to loopback. No application login is implemented.
