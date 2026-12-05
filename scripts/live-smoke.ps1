# Opt-in personal subscription smoke test. Run from the repository root after a native build.
$ErrorActionPreference = 'Stop'
if ($env:HARNESS_LIVE -ne '1') { throw 'Set HARNESS_LIVE=1 to authorize a live planning and implementation turn.' }
$testId = [guid]::NewGuid().ToString('N')
$db = "harness_smoke_$testId"
$fixture = New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) $db)
$repo = New-Item -ItemType Directory -Path (Join-Path $fixture.FullName 'calculator')
$process = $null
$created = $false
try {
    git -C $repo.FullName init -q -b main
    'export const add = (a, b) => a + b;' | Set-Content (Join-Path $repo.FullName 'math.js')
    git -C $repo.FullName add math.js
    git -C $repo.FullName -c user.email=test@example.invalid -c user.name=Test -c commit.gpgSign=false commit -qm fixture
    if ($LASTEXITCODE) { throw 'Git fixture failed.' }
    docker compose exec -T postgres createdb -U postgres $db
    if ($LASTEXITCODE) { throw 'Test database creation failed.' }
    $created = $true
    $password = ((Get-Content .env | Where-Object { $_ -like 'HARNESS_DB_PASSWORD=*' }) -split '=',2)[1]
    $env:ConnectionStrings__Harness = "Host=127.0.0.1;Port=55438;Database=$db;Username=postgres;Password=$password"
    $env:Harness__Roots = $fixture.FullName
    $env:Harness__Worktrees = Join-Path $fixture.FullName 'worktrees'
    $env:ASPNETCORE_WEBROOT = (Resolve-Path client/dist).Path
    $process = Start-Process -FilePath (Resolve-Path 'src/Harness.Web/bin/Debug/net10.0/Harness.Web.exe').Path -ArgumentList '--urls','http://127.0.0.1:15189' -WorkingDirectory (Resolve-Path 'src/Harness.Web').Path -WindowStyle Hidden -PassThru
    for ($i=0; $i -lt 20; $i++) {
        if ($process.HasExited) { throw 'The test host stopped.' }
        try { Invoke-RestMethod 'http://127.0.0.1:15189/health' | Out-Null; break } catch { Start-Sleep 1 }
    }
    if ($process.HasExited) { throw 'The test host stopped.' }
    node client/tests/live-smoke.mjs
    if ($LASTEXITCODE) { throw 'Browser flow failed.' }
    $original = Get-Content (Join-Path $repo.FullName 'math.js') -Raw
    $modified = Get-ChildItem $env:Harness__Worktrees -Filter math.js -Recurse
    if ($original -match 'subtract' -or $modified.Count -ne 1 -or (Get-Content $modified.FullName -Raw) -notmatch 'subtract') { throw 'Unexpected checkout or worktree content.' }
    node --input-type=module -e "import {pathToFileURL} from 'node:url'; const m = await import(pathToFileURL(process.argv[1])); if (m.subtract(9, 4) !== 5 || m.add(2, 3) !== 5) process.exit(1)" $modified.FullName
    if ($LASTEXITCODE) { throw 'Arithmetic acceptance failed.' }
    Write-Host 'Verified subtraction, addition, the agent change on disk and an untouched checkout.'
} finally {
    if ($process -and !$process.HasExited) { Stop-Process -Id $process.Id; $process.WaitForExit() }
    if ($created) { docker compose exec -T postgres dropdb -U postgres $db }
    $expected = [IO.Path]::GetFullPath((Join-Path ([IO.Path]::GetTempPath()) $db))
    if ($fixture.FullName -eq $expected -and $db -match '^harness_smoke_[a-f0-9]{32}$') {
        Remove-Item -LiteralPath $fixture.FullName -Force -Recurse
    }
}
