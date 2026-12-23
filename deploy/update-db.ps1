# Génère deploy.sql, le copie sur le serveur Linux et l'applique (avec sauvegarde, voir update-db.sh).
# Usage: .\update-db.ps1 -Server utilisateur@serveur -Database nom_de_la_base [-GenerateOnly]
param(
    [string]$Server,
    [ValidatePattern('^[A-Za-z0-9_][A-Za-z0-9_-]*$')][string]$Database,
    [switch]$GenerateOnly
)

$ErrorActionPreference = 'Stop'
if (-not $GenerateOnly -and (-not $Server -or -not $Database)) {
    throw 'Indiquez -Server et -Database (ou -GenerateOnly).'
}

function Invoke-Step($label, [scriptblock]$command) {
    Write-Host "==> $label" -ForegroundColor Cyan
    & $command
    if ($LASTEXITCODE -ne 0) { throw "$label a échoué (code $LASTEXITCODE)" }
}

$sql = Join-Path $PSScriptRoot 'deploy.sql'

Push-Location (Join-Path $PSScriptRoot '..\backend')
try {
    Invoke-Step 'Génération de deploy.sql' { dotnet ef migrations script --idempotent -o $sql }

    if ($GenerateOnly) { return }

    # copie dans le répertoire personnel distant ; -t permet à sudo de demander le mot de passe
    Set-Location $PSScriptRoot
    Invoke-Step "Copie vers $Server" { scp deploy.sql update-db.sh "${Server}:" }
    Invoke-Step "Mise à jour de la base $Database" { ssh -t $Server "bash update-db.sh $Database" }
}
finally { Pop-Location }

Write-Host 'Base à jour.' -ForegroundColor Green
