param([switch]$DebugDependencies)
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot/Initialize-Local.ps1"
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    if ($DebugDependencies) {
        docker compose --env-file LOCAL/compose.env -f compose.yaml -f compose.debug.yaml up -d --wait postgres seaweed caddy
    } else {
        docker compose --env-file LOCAL/compose.env --profile full up -d --build --wait
    }
    if ($LASTEXITCODE -ne 0) { throw 'Container startup failed.' }
    if (-not $DebugDependencies) {
        $port = 8080
        foreach ($line in Get-Content LOCAL/compose.env) { if ($line -match '^MEME_PORT=(\d+)$') { $port = [int]$Matches[1] } }
        $ready = $false
        for ($attempt = 0; $attempt -lt 30; $attempt++) {
            try { $health = Invoke-RestMethod "http://localhost:$port/health" -TimeoutSec 2; $ready = $health.status -eq 'ready' } catch { $ready = $false }
            if ($ready) { break }
            Start-Sleep -Seconds 1
        }
        if (-not $ready) { throw 'Application did not become ready. Inspect docker compose logs server.' }
        Write-Host "Ready: http://localhost:$port"
    } else {
        Write-Host 'Storage is ready. Start the server debugger, then open http://localhost:8080.'
    }
} finally { Pop-Location }
