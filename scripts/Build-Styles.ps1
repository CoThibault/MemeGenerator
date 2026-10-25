$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$tools = Join-Path $root 'LOCAL/tools'
New-Item -ItemType Directory -Force $tools | Out-Null
$cli = Join-Path $tools 'tailwindcss-4.3.3.exe'
if (-not (Test-Path $cli)) {
    Invoke-WebRequest 'https://github.com/tailwindlabs/tailwindcss/releases/download/v4.3.3/tailwindcss-windows-x64.exe' -OutFile $cli
}
Push-Location $root
try {
    & $cli -i src/MemeGenerator.Client/Styles/input.css -o src/MemeGenerator.Client/wwwroot/css/app.css --minify
    if ($LASTEXITCODE -ne 0) { throw 'Tailwind compilation failed.' }
} finally { Pop-Location }
