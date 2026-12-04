#requires -Version 7.0
<#
.SYNOPSIS
Baut und prüft Sims4-Translate vollständig: Werkzeuge, Fach- und Oberflächenprüfungen, MSI und gepackte Funktionsprüfung.
.DESCRIPTION
Das MSI entsteht mit dotnet build des WiX-Projekts unter build/sims4-translate/delivery. Die dabei veröffentlichte
Anwendung besteht danach die gepackte Package-, Wörterbuch- und Icon-Prüfung. Installiert wird nichts; Installation,
Update und Deinstallation prüft die Installer-Abnahme des Bausteins windows-release auf dem Runner.
#>
[CmdletBinding()]
param([switch]$SkipTests)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
[xml]$properties = Get-Content -LiteralPath (Join-Path $root 'project/sims4-translate/Directory.Build.props') -Raw
$version = [string]@($properties.Project.PropertyGroup)[0].Version
if ($version -notmatch '^\d+\.\d+$') { throw 'Ungültige Produktversion.' }

function Invoke-Checked([string]$Message, [scriptblock]$Command) {
    & $Command
    if ($LASTEXITCODE -ne 0) { throw $Message }
}

Push-Location $root
try {
    Invoke-Checked 'Logo-/Icon-Werkzeug ist nicht baubar.' { dotnet build project/sims4-translate/tools/BrandAssets/BrandAssets.csproj -c Release --nologo }
    Invoke-Checked 'C#-Werkzeuge sind nicht baubar.' { dotnet build project/sims4-translate/tools/Sims4Translate.Tools/Sims4Translate.Tools.csproj -c Release --nologo }
    if (-not $SkipTests) {
        foreach ($testProject in @('project/sims4-translate/tests/Sims4Translate.Tests/Sims4Translate.Tests.csproj', 'project/sims4-translate/tests/Sims4Translate.UiTests/Sims4Translate.UiTests.csproj')) {
            Invoke-Checked 'Funktionstests fehlgeschlagen.' { dotnet run --project $testProject -c Release }
        }
    }

    $delivery = Join-Path $root 'build/sims4-translate/delivery'
    if (Test-Path -LiteralPath $delivery) { Remove-Item -LiteralPath $delivery -Recurse -Force }
    Invoke-Checked 'MSI-Erstellung fehlgeschlagen.' { dotnet build project/sims4-translate/installer/Sims4Translate.Installer.wixproj -c Release --no-incremental --nologo -o $delivery }
    $msi = @(Get-ChildItem -LiteralPath $delivery -Filter '*.msi' -File)
    if ($msi.Count -ne 1 -or $msi[0].Name -ne "Sims4-Translate-$version.msi") { throw "Erwartet genau Sims4-Translate-$version.msi." }

    $exe = Join-Path $root 'build/sims4-translate/obj/Sims4Translate.Installer/publish/Sims4-Translate.exe'
    $meta = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
    if ($meta.ProductName -ne 'Sims4-Translate' -or $meta.ProductVersion -ne $version) { throw 'Produktname oder Version der verpackten Anwendung stimmt nicht.' }
    $smoke = Join-Path $root ('build/sims4-translate/packaged-smoke-' + [guid]::NewGuid().ToString('N'))
    try {
        $process = Start-Process -FilePath $exe -ArgumentList @('--smoke-test', ('"' + $smoke + '"')) -WindowStyle Hidden -PassThru
        if (-not $process.WaitForExit(60000)) { $process.Kill(); $process.WaitForExit(); throw 'Zeitlimit der gepackten Funktionsprüfung überschritten.' }
        if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath (Join-Path $smoke 'result.json'))) { throw 'Gepackte Anwendung besteht die Package-/Wörterbuch-/Icon-Prüfung nicht.' }
    } finally {
        if (Test-Path -LiteralPath $smoke) { Remove-Item -LiteralPath $smoke -Recurse -Force }
    }
    Write-Host "MSI unter build/sims4-translate/delivery/$($msi[0].Name) erstellt und verpackte Anwendung geprüft."
} finally { Pop-Location }
