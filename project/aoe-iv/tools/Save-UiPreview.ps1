#requires -Version 7.0
<#
.SYNOPSIS
Prüft die Oberfläche isoliert (Layout, Infobereich, Autostart in eigenem Registrierungsschlüssel) und legt Vorschaubilder ab.
.PARAMETER OutputDirectory
Zielordner der Aufnahmen; ohne Angabe build/aoe-iv/ui-preview. Für die Dokumentation docs/screenshots angeben.
#>
[CmdletBinding()]
param([string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repositoryRoot = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $repositoryRoot 'build\aoe-iv\ui-preview' }
$capturePath = [System.IO.Path]::GetFullPath($OutputDirectory)
$stagingPath = Join-Path $repositoryRoot ('build\aoe-iv\ui-capture-' + [guid]::NewGuid().ToString('N'))
try {
    dotnet run --project (Join-Path $PSScriptRoot 'UiPreview\UiPreview.csproj') -c Release -- $stagingPath
    if ($LASTEXITCODE -ne 0) { throw 'Die isolierte UI-Aufnahme oder Layoutprüfung ist fehlgeschlagen.' }
    New-Item -ItemType Directory -Path $capturePath -Force | Out-Null
    Get-ChildItem -LiteralPath $stagingPath -Filter '*.png' -File | ForEach-Object {
        Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $capturePath $_.Name) -Force
    }
}
finally {
    if (Test-Path -LiteralPath $stagingPath) { Remove-Item -LiteralPath $stagingPath -Recurse -Force }
}
Write-Output "Vollständige neue Aufnahmen übernommen: $capturePath"
