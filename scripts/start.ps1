# Run the web host as the signed-in desktop user. Postgres stays in Docker.
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
if (!(Test-Path .env)) { "HARNESS_DB_PASSWORD=$([guid]::NewGuid().ToString('N'))" | Set-Content .env -Encoding ascii }
$settings = Get-Content .env | Where-Object { $_ -match '^HARNESS_[A-Z_]+=' } | ConvertFrom-StringData
$password = $env:HARNESS_DB_PASSWORD ?? $settings.HARNESS_DB_PASSWORD
$port = $env:HARNESS_DB_PORT ?? $settings.HARNESS_DB_PORT ?? '55438'
$web = $env:HARNESS_PORT ?? $settings.HARNESS_PORT ?? '5187'
if (!$password) { throw 'The local database needs HARNESS_DB_PASSWORD in .env.' }
docker compose up -d --wait postgres
if ($LASTEXITCODE) { throw 'Start Docker Desktop and retry.' }
npm --prefix client ci
if ($LASTEXITCODE) { throw 'Client dependencies failed.' }
npm --prefix client run build
if ($LASTEXITCODE) { throw 'Client build failed.' }
dotnet restore --locked-mode
if ($LASTEXITCODE) { throw 'Locked restore failed.' }
dotnet build src/Harness.Web --no-restore
if ($LASTEXITCODE) { throw 'Host build failed.' }
docker compose stop web
if ($LASTEXITCODE) { throw 'Could not stop the container web host.' }
$env:ConnectionStrings__Harness = "Host=127.0.0.1;Port=$port;Database=harness;Username=postgres;Password=$password"
$env:ASPNETCORE_WEBROOT = (Resolve-Path client/dist).Path
Write-Host "Opening Harness at http://127.0.0.1:$web"
dotnet run --no-build --no-launch-profile --project src/Harness.Web --urls "http://127.0.0.1:$web"
exit $LASTEXITCODE
