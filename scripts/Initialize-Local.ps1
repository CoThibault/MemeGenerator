$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$local = Join-Path $root 'LOCAL'
New-Item -ItemType Directory -Force $local | Out-Null
$utf8 = New-Object System.Text.UTF8Encoding($false)
function Write-NewFile([string]$name, [string]$value) {
    $path = Join-Path $local $name
    if (-not (Test-Path -LiteralPath $path)) { [IO.File]::WriteAllText($path, $value, $utf8) }
}
function New-Secret {
    $bytes = New-Object byte[] 32
    $random = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $random.GetBytes($bytes) } finally { $random.Dispose() }
    return [BitConverter]::ToString($bytes).Replace('-', '').ToLowerInvariant()
}
Write-NewFile 'database-password.txt' (New-Secret)
Write-NewFile 's3-access-key.txt' (New-Secret)
Write-NewFile 's3-secret-key.txt' (New-Secret)
$password = [IO.File]::ReadAllText((Join-Path $local 'database-password.txt')).Trim()
$access = [IO.File]::ReadAllText((Join-Path $local 's3-access-key.txt')).Trim()
$secret = [IO.File]::ReadAllText((Join-Path $local 's3-secret-key.txt')).Trim()
Write-NewFile 's3.json' (@{identities=@(@{name='application';credentials=@(@{accessKey=$access;secretKey=$secret});actions=@('Admin','Read','Write','List','Tagging')})} | ConvertTo-Json -Depth 8)
Write-NewFile 'settings.json' (@{ConnectionStrings=@{Database="Host=localhost;Port=54329;Database=memes;Username=memes;Password=$password;Timeout=15;Command Timeout=30"};Storage=@{Endpoint='http://localhost:8339';AccessKey=$access;SecretKey=$secret;Bucket='templates'}} | ConvertTo-Json -Depth 8)
Write-NewFile 'compose.env' "MEME_BIND=127.0.0.1`nMEME_PORT=8080`nMEME_HOST=localhost`nMEME_HTTPS_PORT=8443`n"
Write-Host 'Local configuration is ready. Existing secrets were preserved.'
