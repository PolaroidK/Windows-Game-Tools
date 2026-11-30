[CmdletBinding()]
param([string]$SetupPath)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'WorkingFiles.ps1')
$repoRoot=(Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
[xml]$product=Get-Content -LiteralPath (Join-Path $repoRoot 'project/anno117-mod-tool/Anno117ModStudio/Anno117ModStudio.csproj') -Raw
$version=[string]$product.Project.PropertyGroup.Version
if($version -notmatch '^\d+\.\d+$'){throw 'Ungültige Produktversion.'}
if(-not $SetupPath){$SetupPath=Join-Path $repoRoot ("build/anno117-mod-tool/delivery/Anno117ModStudio-$version-win-x64-Setup.exe")}
$SetupPath=(Resolve-Path -LiteralPath $SetupPath).Path
$previousTemp=$env:TEMP
$previousTmp=$env:TMP
if($env:GITHUB_ACTIONS -eq 'true' -and $env:RUNNER_ENVIRONMENT -eq 'github-hosted'){
    if([string]::IsNullOrWhiteSpace($env:RUNNER_TEMP) -or -not [IO.Path]::IsPathFullyQualified($env:RUNNER_TEMP) -or -not (Test-Path -LiteralPath $env:RUNNER_TEMP -PathType Container)) {throw 'Das temporäre Verzeichnis des GitHub-Runners fehlt.'}
    $env:TEMP=$env:RUNNER_TEMP
    $env:TMP=$env:RUNNER_TEMP
}
$testRoot=Join-Path ([IO.Path]::GetTempPath()) ('Anno117ModStudio-Installation-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testRoot|Out-Null
$previousRoot=$env:ANNO117_MOD_STUDIO_TEST_ROOT
$previousBundle=$env:DOTNET_BUNDLE_EXTRACT_BASE_DIR
$previousFail=$env:ANNO117_MOD_STUDIO_TEST_FAIL_AT
$env:ANNO117_MOD_STUDIO_TEST_ROOT=$testRoot
$env:DOTNET_BUNDLE_EXTRACT_BASE_DIR=Join-Path $testRoot 'bundles'
$install=Join-Path $testRoot 'install'
$executable=Join-Path $install 'Anno117ModStudio.exe'
$shortcut=Join-Path $testRoot 'Startmenu/Anno 117 Mod Studio.lnk'
$key=$null
function Invoke-Isolated([string]$Binary,[string]$Action,[int]$ExpectedExit=0){
    $resultPath=Join-Path $testRoot 'result.json'
    if(Test-Path -LiteralPath $resultPath){Move-WorkingItemToRecycleBin -LiteralPath $resultPath -Root $testRoot}
    $process=Start-Process -FilePath $Binary -ArgumentList $Action -WindowStyle Hidden -PassThru
    if(-not $process.WaitForExit(60000)){$process.Kill($true);throw 'Die isolierte Installerprüfung hat ihr Zeitlimit überschritten.'}
    $process.Refresh()
    $result=if(Test-Path -LiteralPath $resultPath){Get-Content -LiteralPath $resultPath -Raw}else{'Keine Ergebnisdatei erzeugt.'}
    if($process.ExitCode -ne $ExpectedExit){throw "Isolierter Aufruf $Action meldet $($process.ExitCode), erwartet $ExpectedExit. Ergebnis: $result"}
    if(-not(Test-Path -LiteralPath $resultPath)){throw "Isolierter Aufruf $Action hat keine Ergebnisdatei erzeugt."}
    return $result|ConvertFrom-Json
}
try {
    $env:ANNO117_MOD_STUDIO_TEST_FAIL_AT=''
    $proof=Invoke-Isolated $SetupPath '--test-install'
    if(-not $proof.ok -or $proof.licenseCharacters -lt 10000){throw 'Installer oder eingebettete Lizenztexte fehlen.'}
    $key='HKCU:\'+$proof.registryKey
    $expectedKey='HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Anno117ModStudio-Test-'
    if(-not $key.StartsWith($expectedKey,[StringComparison]::Ordinal)){throw 'Kein isolierter Windows-Deinstallationseintrag.'}
    $entry=Get-ItemProperty -LiteralPath $key
    if($entry.DisplayVersion -ne $version -or $entry.InstallLocation -ne $install){throw 'Windows-Installationsmetadaten stimmen nicht.'}
    $link=(New-Object -ComObject WScript.Shell).CreateShortcut($shortcut)
    if($link.TargetPath -ne $executable -or -not $link.IconLocation.StartsWith($executable,[StringComparison]::OrdinalIgnoreCase)){throw 'Startmenü-Verknüpfung stimmt nicht.'}
    if((Get-FileHash -LiteralPath $executable).Hash -ne (Get-FileHash -LiteralPath $SetupPath).Hash){throw 'Die installierte EXE weicht vom Setup ab.'}
    $notices=Get-Content -LiteralPath (Join-Path $install 'THIRD_PARTY_NOTICES.txt') -Raw
    if(-not $notices.Contains('Ruman Gerst') -or -not $notices.Contains('.NET Foundation')){throw 'RDA- oder .NET-Lizenznachweis fehlt.'}
    $metadata=[Diagnostics.FileVersionInfo]::GetVersionInfo($executable)
    if($metadata.ProductVersion -ne $version -or $metadata.FileVersion -ne ($version + '.0.0')){throw 'EXE-Produktversion stimmt nicht.'}
    New-Item -ItemType Directory -Path (Join-Path $testRoot 'data') -Force|Out-Null
    $sentinel=Join-Path $testRoot 'data/nutzerdaten.txt'
    'Synthetische Einstellungen bleiben erhalten.'|Set-Content -LiteralPath $sentinel -Encoding utf8
    $sentinelHash=(Get-FileHash -LiteralPath $sentinel).Hash
    $started=Invoke-Isolated $executable '--test-start'
    if(-not $started.ok){throw 'Die installierte WPF-Anwendung startet nicht.'}
    $oldFile=Join-Path $install 'vorherige-programmdatei.txt'
    'Nur vorheriger Programmstand'|Set-Content -LiteralPath $oldFile
    $shortcutHash=(Get-FileHash -LiteralPath $shortcut).Hash
    foreach($phase in @('after-copy','after-promotion','after-shortcut','after-registry')){
        $env:ANNO117_MOD_STUDIO_TEST_FAIL_AT=$phase
        $failed=Invoke-Isolated $SetupPath '--test-install' 12
        if($failed.ok -or -not(Test-Path -LiteralPath $oldFile) -or (Get-FileHash -LiteralPath $shortcut).Hash -ne $shortcutHash){throw "Rücksicherung nach $phase ist fehlgeschlagen."}
        if((Get-ItemProperty -LiteralPath $key).InstallLocation -ne $install){throw 'Rücksicherung des Windows-Eintrags ist fehlgeschlagen.'}
    }
    $env:ANNO117_MOD_STUDIO_TEST_FAIL_AT=''
    $updated=Invoke-Isolated $SetupPath '--test-install'
    if(-not $updated.ok -or (Test-Path -LiteralPath $oldFile)){throw 'Erfolgreiches Update ersetzt den Programmstand nicht vollständig.'}
    $null=Invoke-Isolated $executable '--test-uninstall'
    for($attempt=0;$attempt -lt 100 -and (Test-Path -LiteralPath $install);$attempt++){Start-Sleep -Milliseconds 100}
    if((Test-Path -LiteralPath $install) -or (Test-Path -LiteralPath $key) -or (Test-Path -LiteralPath $shortcut)){throw 'Deinstallation wurde nicht vollständig beendet.'}
    if((Get-FileHash -LiteralPath $sentinel).Hash -ne $sentinelHash){throw 'Persönliche Daten wurden durch das Update oder die Deinstallation verändert.'}
    if(@(Get-ChildItem -LiteralPath $testRoot -Directory | Where-Object {$_.Name -like 'install.previous-*' -or $_.Name -like 'install.installing-*'}).Count){throw 'Vorherige Installationsstufen wurden nach erfolgreicher Prüfung nicht aufgeräumt.'}
    Write-Output 'Installer bestanden: Erstinstallation, native WPF-Ausgabe, Metadaten, Icon-Verweis, Lizenzen, vier Rücksicherungen, Aktualisierung, Deinstallation und Erhalt der Testdaten.'
} finally {
    $env:ANNO117_MOD_STUDIO_TEST_ROOT=$previousRoot
    $env:DOTNET_BUNDLE_EXTRACT_BASE_DIR=$previousBundle
    $env:ANNO117_MOD_STUDIO_TEST_FAIL_AT=$previousFail
    if($key -and (Test-Path -LiteralPath $key) -and $key.StartsWith('HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Anno117ModStudio-Test-',[StringComparison]::Ordinal)){Remove-Item -LiteralPath $key -Recurse -Force}
    try { Move-WorkingItemToRecycleBin -LiteralPath $testRoot -Root ([IO.Path]::GetTempPath()) }
    finally { $env:TEMP=$previousTemp; $env:TMP=$previousTmp }
}
