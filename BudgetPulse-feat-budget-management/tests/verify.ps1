$ErrorActionPreference = 'Stop'
$solution = Split-Path $PSScriptRoot -Parent
$project = Join-Path $solution 'BudgetPulse'
$previousConnection = $env:ConnectionStrings__DefaultConnection
$previousEnvironment = $env:ASPNETCORE_ENVIRONMENT
$server = $null
Push-Location $solution
try {
    if (Get-NetTCPConnection -State Listen -LocalPort 5198 -ErrorAction SilentlyContinue) {
        throw 'Port 5198 is occupied. Stop the existing listener before running the suite.'
    }
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:ConnectionStrings__DefaultConnection = 'Server=(localdb)\mssqllocaldb;Database=BudgetPulseVerification;Trusted_Connection=True'
    dotnet tool restore
    if ($LASTEXITCODE) { throw 'Tool restore failed.' }
    dotnet build BudgetPulse.slnx
    if ($LASTEXITCODE) { throw 'Build failed.' }
    dotnet ef database update --context ApplicationDbContext --project BudgetPulse --no-build
    if ($LASTEXITCODE) { throw 'Verification database migration failed.' }
    $server = Start-Process dotnet -ArgumentList 'bin/Debug/net10.0/BudgetPulse.dll','--urls','http://127.0.0.1:5198' -WorkingDirectory $project -WindowStyle Hidden -PassThru
    $ready = $false
    for ($i = 0; $i -lt 60; $i++) {
        if ($server.HasExited) { throw 'Verification server exited before becoming ready.' }
        try {
            $ready = (Invoke-WebRequest http://127.0.0.1:5198 -UseBasicParsing -TimeoutSec 2).StatusCode -eq 200
        } catch [System.Net.WebException] { Start-Sleep -Milliseconds 500 }
        if ($ready) { break }
    }
    if (!$ready) { throw 'Verification server startup timed out.' }
    python tests/acceptance.py
    if ($LASTEXITCODE) { throw 'Acceptance checks failed.' }
} finally {
    if ($server -and !$server.HasExited) { $server.Kill() }
    $env:ConnectionStrings__DefaultConnection = $previousConnection
    $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment
    Pop-Location
}
