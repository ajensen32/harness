# Run from the repository root. The isolated stack owns only synthetic test data.
$ErrorActionPreference = 'Stop'
$project = 'harness-e2e-' + [guid]::NewGuid().ToString('N')
$env:HARNESS_DB_PORT = '15438'
$env:HARNESS_PORT = '15187'
$env:HARNESS_DB_PASSWORD = [guid]::NewGuid().ToString('N')
try {
    docker compose -p $project up -d --build --wait
    if ($LASTEXITCODE) { throw 'Test stack failed to start' }
    $ready = $false
    for ($i = 0; $i -lt 45; $i++) {
        try {
            Invoke-RestMethod 'http://127.0.0.1:15187/health' | Out-Null
            $ready = $true
            break
        } catch { Start-Sleep 1 }
    }
    if (!$ready) { throw 'Test host did not become ready' }
    npm --prefix client test
    if ($LASTEXITCODE) { throw 'Playwright failed' }
    $saved = docker compose -p $project exec -T postgres psql -U postgres -d harness -Atc 'SELECT "Repository", "Goal" FROM "Projects" WHERE "Repository" = ''sample/engine'''
    if ($LASTEXITCODE -or "$saved" -ne 'sample/engine|Reduce build times') { throw 'Unexpected stored project' }
    Write-Host 'Verified the saved project directly in PostgreSQL.'
} finally {
    docker compose -p $project down --volumes --rmi local
}
