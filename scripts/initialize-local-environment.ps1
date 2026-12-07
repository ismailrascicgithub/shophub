[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"

$repositoryRoot = Split-Path -Parent $PSScriptRoot

$examplePath = Join-Path $repositoryRoot ".env.example"
$environmentPath = Join-Path $repositoryRoot ".env"

if (-not (Test-Path $examplePath)) {
    throw ".env.example was not found."
}

if (Test-Path $environmentPath) {
    Write-Host ".env already exists."
    Write-Host "Existing configuration was not modified."
    return
}

function New-LocalPassword {
    $randomPart = [Guid]::NewGuid().ToString("N")

    return "Sh!${randomPart}9a"
}

$lines = Get-Content $examplePath

$generatedLines = foreach ($line in $lines) {
    if ($line -match '^([A-Z0-9_]+)=REPLACE_WITH_STRONG_PASSWORD$') {
        $variableName = $matches[1]
        $password = New-LocalPassword

        "$variableName=$password"
    }
    else {
        $line
    }
}

$generatedLines |
    Set-Content -Path $environmentPath -Encoding utf8

Write-Host ""
Write-Host "Local environment configuration created."
Write-Host "Configuration file: $environmentPath"
Write-Host ""
Write-Host "Demo customer username: customer.demo"
Write-Host "Demo administrator username: admin.demo"
Write-Host ""
Write-Host "Demo passwords are stored in the local .env file."
Write-Host "Do not commit or share this file."
Write-Host ""
Write-Host "Start ShopHub with:"
Write-Host "docker compose up -d --build"