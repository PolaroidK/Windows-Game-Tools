#requires -Version 7.0
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
. "$PSScriptRoot/WorkingFiles.ps1"
$buildRoot=Join-Path $root 'build/sims4-translate'
$id=[guid]::NewGuid().ToString('N')
$work=Join-Path $buildRoot ("installer-test-"+$id)
$testRoot=Join-Path $work 'application'
$profile=Join-Path $work 'profile'
$key="HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Sims4Translate-Test-$($id)_is1"
[xml]$properties=Get-Content -LiteralPath (Join-Path $root 'project/sims4-translate/Directory.Build.props') -Raw
$version=[string]$properties.Project.PropertyGroup.Version
$setup=Join-Path $root ("build/sims4-translate/delivery/Sims4-Translate-Setup-$version.exe")
$exe=Join-Path $testRoot 'Sims4-Translate.exe'
$uninstalled=$false
$sentinelCreated=$false
$completed=$false
function Invoke-TestProcess([string]$File,[string[]]$Arguments,[int]$Timeout=120000) {
    $process=Start-Process -FilePath $File -ArgumentList $Arguments -WindowStyle Hidden -PassThru
    if(-not $process.WaitForExit($Timeout)) { $process.Kill(); $process.WaitForExit(); throw "Zeitlimit: $([IO.Path]::GetFileName($File))" }
    if($process.ExitCode -ne 0){throw "Prüfprozess fehlgeschlagen: $([IO.Path]::GetFileName($File)), Code $($process.ExitCode)"}
}
New-Item -ItemType Directory -Path $work,$profile -Force | Out-Null
try {
    $arguments=@('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/NOCLOSEAPPLICATIONS','/SP-','/SMTEST=1',("/SMTESTID="+$id),'/NOICONS','/TASKS=',('/DIR="'+$testRoot+'"'),('/LOG="'+(Join-Path $work 'install.log')+'"'))
    Invoke-TestProcess $setup $arguments
    if(-not (Test-Path -LiteralPath $exe)){throw 'Installierte Programmdatei fehlt.'}
    $meta=[Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
    if($meta.ProductName -ne 'Sims4-Translate' -or $meta.ProductVersion -ne $version){throw 'Produktmetadaten stimmen nicht.'}
    $entry=Get-ItemProperty -LiteralPath $key
    if($entry.DisplayName -ne 'Sims4-Translate' -or $entry.DisplayVersion -ne $version){throw 'Isolierter Windows-Eintrag stimmt nicht.'}
    foreach($name in @('dotnet-LICENSE.txt','dotnet-ThirdPartyNotices.txt','windowsdesktop-LICENSE.txt')) {
        if((Get-FileHash (Join-Path $testRoot ("Lizenzen/"+$name))).Hash -ne (Get-FileHash (Join-Path $root ("project/sims4-translate/licenses/"+$name))).Hash){throw "Laufzeitlizenz weicht ab: $name"}
    }
    # Wiederinstallation muss eigene Testdateien und das getrennte Profil erhalten.
    $sentinel=Join-Path $testRoot 'preserve.txt'
    Set-Content -LiteralPath $sentinel -Value 'Eigene Testdatei bleibt erhalten.' -Encoding utf8
    Set-Content -LiteralPath (Join-Path $profile 'preserve.txt') -Value 'Getrenntes Benutzerprofil.' -Encoding utf8
    $sentinelHash=(Get-FileHash $sentinel).Hash
    $sentinelCreated=$true
    Invoke-TestProcess $setup $arguments
    if((Get-FileHash $sentinel).Hash -ne $sentinelHash){throw 'Wiederinstallation verändert fremde Dateien.'}
    $smoke=Join-Path $work 'smoke'
    Invoke-TestProcess $exe @('--smoke-test',('"'+$smoke+'"'))
    $result=Get-Content -LiteralPath (Join-Path $smoke 'result.json') -Raw | ConvertFrom-Json
    if(-not $result.packageRoundtrip -or -not $result.embeddedIcon -or $result.germanLocale -ne 8 -or $result.dictionaryCount -lt 700){throw 'Installierter Funktionstest ist unvollständig.'}
    # Echter Erststart derselben installierten EXE mit ausdrücklich getrenntem Profil.
    $gui=Start-Process -FilePath $exe -ArgumentList @('--data-dir',('"'+$profile+'"')) -WindowStyle Hidden -PassThru
    try {
        $deadline=[Diagnostics.Stopwatch]::StartNew()
        do { Start-Sleep -Milliseconds 200; $gui.Refresh() } while(-not $gui.HasExited -and $gui.MainWindowHandle -eq 0 -and $deadline.ElapsedMilliseconds -lt 30000)
        if($gui.HasExited -or $gui.MainWindowHandle -eq 0 -or -not $gui.Responding){throw 'Installierte WPF-Oberfläche startet nicht.'}
        if(-not (Test-Path -LiteralPath (Join-Path $profile 'dictionary/Deutsch_Master.dct'))){throw 'Erststart legt kein isoliertes Wörterbuch an.'}
        if(-not $gui.CloseMainWindow() -or -not $gui.WaitForExit(15000)){throw 'Installierte Oberfläche beendet sich nicht regulär.'}
        if($gui.ExitCode -ne 0){throw 'Installierte Oberfläche meldet einen Fehler.'}
    } finally { if(-not $gui.HasExited){$gui.Kill();$gui.WaitForExit()} }
    $completed=$true
} finally {
    $uninstaller=Join-Path $testRoot 'unins000.exe'
    if(Test-Path -LiteralPath $uninstaller) {
        Invoke-TestProcess $uninstaller @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART',('/LOG="'+(Join-Path $work 'uninstall.log')+'"'))
        $pending=Join-Path $testRoot '_unins-done.tmp'
        for($attempt=0;$attempt -lt 50 -and ((Test-Path -LiteralPath $exe) -or (Test-Path -LiteralPath $key) -or (Test-Path -LiteralPath $uninstaller) -or (Test-Path -LiteralPath $pending));$attempt++){Start-Sleep -Milliseconds 200}
        if((Test-Path -LiteralPath $exe) -or (Test-Path -LiteralPath $key) -or (Test-Path -LiteralPath $uninstaller) -or (Test-Path -LiteralPath $pending)){throw 'Testinstallation wurde nicht vollständig entfernt.'}
        $uninstalled=$true
    }
    if($uninstalled -and $sentinelCreated) {
        if(-not (Test-Path -LiteralPath (Join-Path $profile 'preserve.txt'))){throw 'Deinstallation verändert das getrennte Benutzerprofil.'}
        if(-not (Test-Path -LiteralPath (Join-Path $testRoot 'preserve.txt'))){throw 'Deinstallation löscht eine fremde Datei.'}
    }
    if($uninstalled -and $completed){Move-WorkingItemToRecycleBin -LiteralPath $work -Root $buildRoot}
}
Write-Host 'Installation, Wiederinstallation, isolierter Erststart, Package-Bearbeitung, Lizenzen, Datenerhalt und Deinstallation erfolgreich geprüft.'
