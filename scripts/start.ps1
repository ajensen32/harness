# Run the web host as the signed-in desktop user. Postgres stays in Docker.
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
$onWindows = $env:OS -eq 'Windows_NT'
$npm = if ($onWindows) { 'npm.cmd' } else { 'npm' }
if (!(Test-Path .env)) { "HARNESS_DB_PASSWORD=$([guid]::NewGuid().ToString('N'))" | Set-Content .env -Encoding ascii }
$settings = Get-Content .env | Where-Object { $_ -match '^HARNESS_[A-Z_]+=' } | ConvertFrom-StringData
function Read-Setting($name, $fallback) {
    $value = [Environment]::GetEnvironmentVariable($name)
    if ($value) { return $value }
    if ($settings[$name]) { return $settings[$name] }
    return $fallback
}
$password = Read-Setting 'HARNESS_DB_PASSWORD' ''
$port = Read-Setting 'HARNESS_DB_PORT' '55438'
$web = Read-Setting 'HARNESS_PORT' '5187'
if (!$password) { throw 'The local database needs HARNESS_DB_PASSWORD in .env.' }
if ($onWindows -and $env:PROCESSOR_ARCHITECTURE -eq 'AMD64' -and !(Get-Command copilot -ErrorAction SilentlyContinue)) {
    $tools = Join-Path $env:LOCALAPPDATA 'Harness/tools'
    if (!(Test-Path (Join-Path $tools 'node_modules/@github/copilot-win32-x64/copilot.exe'))) {
        & $npm install --prefix $tools '@github/copilot@1.0.121' --no-audit --no-fund
        if ($LASTEXITCODE) { Write-Warning 'Copilot login helper unavailable. Install GitHub Copilot CLI and use copilot login.' }
    }
}
docker compose up -d --wait postgres
if ($LASTEXITCODE) { throw 'Start Docker Desktop and retry.' }
& $npm --prefix client ci
if ($LASTEXITCODE) { throw 'Client dependencies failed.' }
& $npm --prefix client run build
if ($LASTEXITCODE) { throw 'Client build failed.' }
dotnet restore --locked-mode
if ($LASTEXITCODE) { throw 'Locked restore failed.' }
dotnet build src/Harness.Web --no-restore
if ($LASTEXITCODE) { throw 'Host build failed.' }
docker compose stop web
if ($LASTEXITCODE) { throw 'Could not stop the container web host.' }
$env:ConnectionStrings__Harness = "Host=127.0.0.1;Port=$port;Database=harness;Username=postgres;Password=$password"
$env:Harness__ClientRoot = (Resolve-Path client).Path
$env:ASPNETCORE_WEBROOT = (Resolve-Path client/dist).Path
Write-Host "Opening Harness at http://127.0.0.1:$web"
dotnet run --no-build --no-launch-profile --project src/Harness.Web --urls "http://127.0.0.1:$web"
exit $LASTEXITCODE
