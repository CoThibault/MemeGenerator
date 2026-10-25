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
    $httpsPort = 8443
    $siteHost = 'localhost'
    foreach ($line in Get-Content LOCAL/compose.env) {
        if ($line -match '^MEME_HTTPS_PORT=(\d+)$') { $httpsPort = [int]$Matches[1] }
        if ($line -match '^MEME_HOST=(.+)$') { $siteHost = $Matches[1].Trim() }
    }
    # Match Compose's environment-over-env-file precedence.
    if ($env:MEME_HTTPS_PORT) { $httpsPort = [int]$env:MEME_HTTPS_PORT }
    if ($env:MEME_HOST) { $siteHost = $env:MEME_HOST }
    $siteUri = [UriBuilder]::new('https', $siteHost, $httpsPort).Uri
    $curlArguments = @('--fail', '--silent', '--show-error', '--max-time', '5')
    if ($siteHost -eq 'localhost') {
        docker compose --env-file LOCAL/compose.env cp caddy:/data/caddy/pki/authorities/local/root.crt LOCAL/caddy-root.crt
        if ($LASTEXITCODE -ne 0) { throw 'Could not export the local HTTPS trust certificate.' }
        # Caddy's local CA has no revocation endpoint; keep chain and hostname checks enabled.
        $curlArguments += @('--ssl-revoke-best-effort', '--cacert', (Join-Path (Get-Location) 'LOCAL/caddy-root.crt'))
        Write-Host 'Local CA exported to LOCAL/caddy-root.crt. Follow the README HTTPS instructions to trust it in your browser.'
    }
    if (-not $DebugDependencies) {
        $healthUri = [Uri]::new($siteUri, 'health')
        $ready = $false
        for ($attempt = 0; $attempt -lt 30; $attempt++) {
            try {
                $response = & curl.exe @curlArguments $healthUri.AbsoluteUri 2>$null
                $ready = $LASTEXITCODE -eq 0 -and ($response | ConvertFrom-Json).status -eq 'ready'
            } catch { $ready = $false }
            if ($ready) { break }
            Start-Sleep -Seconds 1
        }
        if (-not $ready) { throw 'Application HTTPS check failed. Check hostname/certificate trust and docker compose logs server caddy.' }
        Write-Host "Ready: $($siteUri.AbsoluteUri)"
    } else {
        Write-Host "Storage is ready. Start the server debugger, then open $($siteUri.AbsoluteUri)"
    }
} finally { Pop-Location }
