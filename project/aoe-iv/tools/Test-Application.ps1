#requires -Version 7.0
<#
.SYNOPSIS
Baut und prüft AoE4-Cheats vollständig: Release-Build, Core-Tests, isolierte Oberflächenprüfung und MSI.
.DESCRIPTION
Das MSI entsteht mit dotnet build des WiX-Projekts unter build/aoe-iv/delivery. Installiert wird nichts; Installation,
Update und Deinstallation prüft die Installer-Abnahme des Bausteins windows-release auf dem Runner.
#>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$areaRoot = Split-Path -Parent $PSScriptRoot
$repositoryRoot = Split-Path -Parent (Split-Path -Parent $areaRoot)
$testResults = Join-Path $repositoryRoot 'build\aoe-iv\TestResults'
$delivery = Join-Path $repositoryRoot 'build\aoe-iv\delivery'
Push-Location $areaRoot
try {
    [xml]$project = Get-Content -LiteralPath .\Directory.Build.props -Raw
    $version = $project.SelectSingleNode('/Project/PropertyGroup/Version').InnerText
    if ($version -notmatch '^1\.[0-9]+$') { throw 'Öffentliche Versionen müssen dem Schema 1.X entsprechen, zum Beispiel 1.2.' }

    dotnet build .\AoE4Cheats.slnx -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Der Release-Build ist fehlgeschlagen.' }
    dotnet test .\tests\AoE4-Cheat-Tasten.Tests\AoE4-Cheat-Tasten.Tests.csproj -c Release --no-build --logger trx --results-directory $testResults
    if ($LASTEXITCODE -ne 0) { throw 'Die Core-Tests sind fehlgeschlagen.' }
    & (Join-Path $PSScriptRoot 'Save-UiPreview.ps1')

    if (Test-Path -LiteralPath $delivery) { Remove-Item -LiteralPath $delivery -Recurse -Force }
    dotnet build .\installer\AoE4Cheats.Installer.wixproj -c Release --no-incremental --nologo -o $delivery
    if ($LASTEXITCODE -ne 0) { throw 'Das MSI konnte nicht erstellt werden.' }
    $msi = @(Get-ChildItem -LiteralPath $delivery -Filter '*.msi' -File)
    if ($msi.Count -ne 1 -or $msi[0].Name -ne "AoE4-Cheats-$version.msi") { throw "Erwartet genau AoE4-Cheats-$version.msi." }
    $exe = Join-Path $repositoryRoot 'build\aoe-iv\obj\AoE4Cheats.Installer\publish\AoE4-Cheats.exe'
    if ((Get-Item -LiteralPath $exe).VersionInfo.ProductVersion.Trim() -ne $version) { throw 'Die verpackte EXE hat eine abweichende öffentliche Versionsnummer.' }
    Write-Output "Fertig: $($msi[0].FullName) (Version $version)"
}
finally { Pop-Location }
