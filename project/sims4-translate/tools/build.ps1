#requires -Version 7.0
[CmdletBinding()]
param([switch]$SkipTests,[switch]$SkipDesktopExport)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
. "$PSScriptRoot/WorkingFiles.ps1"
[xml]$properties=Get-Content -LiteralPath (Join-Path $root 'project/sims4-translate/Directory.Build.props') -Raw
$version=[string]$properties.Project.PropertyGroup.Version
if ($version -notmatch '^\d+\.\d+$') { throw 'Ungültige Produktversion.' }
Push-Location $root
try {
    & "$PSScriptRoot/check-structure.ps1"
    dotnet build project/sims4-translate/tools/BrandAssets/BrandAssets.csproj -c Release --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Logo-/Icon-Werkzeug ist nicht baubar.' }
    if (-not $SkipTests) {
        foreach ($testProject in @('project/sims4-translate/tests/Sims4Translate.Tests/Sims4Translate.Tests.csproj','project/sims4-translate/tests/Sims4Translate.UiTests/Sims4Translate.UiTests.csproj')) {
            dotnet run --project $testProject -c Release
            if ($LASTEXITCODE -ne 0) { throw 'Funktionstests fehlgeschlagen.' }
        }
    }
    dotnet build project/sims4-translate/tools/Sims4Translate.Tools/Sims4Translate.Tools.csproj -c Release --nologo
    if ($LASTEXITCODE -ne 0) { throw 'C#-Werkzeuge sind nicht baubar.' }
    $publish=Join-Path $root 'build/sims4-translate/installer-input'
    Move-WorkingItemToRecycleBin -LiteralPath $publish -Root (Join-Path $root 'build/sims4-translate')
    dotnet publish project/sims4-translate/src/Sims4Translate/Sims4Translate.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -p:DebugSymbols=false -o $publish
    if ($LASTEXITCODE -ne 0) { throw 'C#-Publish fehlgeschlagen.' }
    $exe=Join-Path $publish 'Sims4-Translate.exe'
    $meta=[Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
    if ($meta.ProductName -ne 'Sims4-Translate' -or $meta.ProductVersion -ne $version) { throw 'Produktname oder Version stimmt nicht.' }
    $smoke=Join-Path $root ('build/sims4-translate/packaged-smoke-'+[guid]::NewGuid().ToString('N'))
    try {
        $process=Start-Process -FilePath $exe -ArgumentList @('--smoke-test',('"'+$smoke+'"')) -WindowStyle Hidden -PassThru
        if(-not $process.WaitForExit(60000)){ $process.Kill(); $process.WaitForExit(); throw 'Zeitlimit der gepackten Funktionsprüfung überschritten.' }
        if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath (Join-Path $smoke 'result.json'))) { throw 'Gepackte Anwendung besteht die Package-/Wörterbuch-/Icon-Prüfung nicht.' }
    } finally { Move-WorkingItemToRecycleBin -LiteralPath $smoke -Root (Join-Path $root 'build/sims4-translate') }
    $compiler=@((Join-Path $env:LOCALAPPDATA 'Programs/Inno Setup 6/ISCC.exe'),'C:/Program Files (x86)/Inno Setup 6/ISCC.exe','C:/Program Files/Inno Setup 6/ISCC.exe') | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if (-not $compiler) { throw 'Inno Setup 6 fehlt.' }
    & $compiler "/DPublishDir=$publish" "/DAppVersion=$version" project/sims4-translate/installer/Sims4-Translate.iss
    if ($LASTEXITCODE -ne 0) { throw 'Setup-Erstellung fehlgeschlagen.' }
    $setup=Join-Path $root ("build/sims4-translate/delivery/Sims4-Translate-Setup-$version.exe")
    if (-not (Test-Path -LiteralPath $setup)) { throw 'Setup fehlt.' }
    if (Get-ChildItem -LiteralPath (Join-Path $root 'build/sims4-translate/delivery') -Force | Where-Object Name -NE ("Sims4-Translate-Setup-$version.exe")) { throw 'Der temporäre Ausgabeordner enthält weitere Dateien.' }
    Write-Host 'Setup lokal unter build/sims4-translate/delivery erstellt. Fertige GitHub-Releases separat mit project/sims4-translate/tools/Publish-LocalRelease.ps1 ablegen.'
    # SkipDesktopExport bleibt für bestehende Aufrufe kompatibel. Ein Build exportiert grundsätzlich nicht.
} finally { Pop-Location }
