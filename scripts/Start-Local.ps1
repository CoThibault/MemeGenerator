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
        $healthHost = "127.0.0.1"
        foreach ($line in Get-Content LOCAL/compose.env) { if ($line -match '^MEME_PORT=(\d+)$') { $port = [int]$Matches[1] } }
        foreach ($line in Get-Content LOCAL/compose.env) { if ($line -match '^MEME_BIND=(.+)$' -and $Matches[1] -notin @('0.0.0.0', '::')) { $healthHost = $Matches[1] } }
        $healthUri = [UriBuilder]::new("http", $healthHost, $port, "health").Uri
        $ready = $false
        for ($attempt = 0; $attempt -lt 30; $attempt++) {
            try { $health = Invoke-RestMethod $healthUri -TimeoutSec 5; $ready = $health.status -eq 'ready' } catch { $ready = $false }
            if ($ready) { break }
            Start-Sleep -Seconds 1
        }
        if (-not $ready) { throw 'Application did not become ready. Inspect docker compose logs server.' }
        Write-Host "Ready: http://localhost:$port"
    } else {
        Write-Host 'Storage is ready. Start the server debugger, then open http://localhost:8080.'
    }
} finally { Pop-Location }
