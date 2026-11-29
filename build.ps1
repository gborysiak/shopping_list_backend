# Construit Angular (dans backend\wwwroot, voir outputPath dans angular.json)
# puis publie l'API et le site dans publish\, seul dossier à déployer.
# Usage: .\build.ps1 [-Configuration Release|Staging] [-SkipAngular] [-SkipDotnet]
param(
    [ValidateSet('Release', 'Staging')][string]$Configuration = 'Release',
    [switch]$SkipAngular,
    [switch]$SkipDotnet
)

$ErrorActionPreference = 'Stop'
$frontend = Join-Path $PSScriptRoot 'frontend'
$api = Join-Path $PSScriptRoot 'backend'
$publish = Join-Path $PSScriptRoot 'publish'

function Invoke-Step($dir, $label, [scriptblock]$command) {
    Write-Host "==> $label" -ForegroundColor Cyan
    Push-Location $dir
    try {
        & $command
        if ($LASTEXITCODE -ne 0) { throw "$label a échoué (code $LASTEXITCODE)" }
    }
    finally { Pop-Location }
}

if (-not $SkipAngular) {
    # Staging change seulement l'adresse de l'API (environment.staging.ts)
    $ngConfig = if ($Configuration -eq 'Release') { 'production' } else { 'staging' }
    Invoke-Step $frontend "Build Angular ($ngConfig)" { npm run build -- --configuration $ngConfig --output-hashing all }
}

if (-not $SkipDotnet) {
    # vidé à chaque fois pour ne pas livrer d'anciens fichiers
    if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }
    Invoke-Step $api 'Publication .NET (Release)' { dotnet publish -p:PublishProfile=FolderProfile -c Release --nologo }
}

Write-Host "Build terminé : $publish" -ForegroundColor Green
