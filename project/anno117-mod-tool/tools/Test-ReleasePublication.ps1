$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'WorkingFiles.ps1')
$temporary=Join-Path ([IO.Path]::GetTempPath()) ('Anno117ModStudio-ReleaseChecks-'+[guid]::NewGuid().ToString('N'))
$repository=Join-Path $temporary 'repository'
$script:remoteFiles=Join-Path $temporary 'remote-files'
$name='Anno117ModStudio-1.0-win-x64-Setup.exe'
$checksum='SHA256SUMS-1.0.txt'
New-Item -ItemType Directory -Path (Join-Path $repository 'project/anno117-mod-tool/tools'),(Join-Path $repository 'project/anno117-mod-tool/Anno117ModStudio'),(Join-Path $repository 'build/anno117-mod-tool/delivery'),$script:remoteFiles -Force|Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Publish-LocalRelease.ps1'),(Join-Path $PSScriptRoot 'WorkingFiles.ps1') -Destination (Join-Path $repository 'project/anno117-mod-tool/tools')
'<Project><PropertyGroup><Version>1.0</Version></PropertyGroup></Project>'|Set-Content -LiteralPath (Join-Path $repository 'project/anno117-mod-tool/Anno117ModStudio/Anno117ModStudio.csproj')
@('/build/','/build/')|Set-Content -LiteralPath (Join-Path $repository '.gitignore')
'Synthetische Setup-Datei'|Set-Content -LiteralPath (Join-Path $repository ('build/anno117-mod-tool/delivery/'+$name)) -Encoding utf8
$hash=(Get-FileHash -LiteralPath (Join-Path $repository ('build/anno117-mod-tool/delivery/'+$name))).Hash.ToLowerInvariant()
"$hash  $name"|Set-Content -LiteralPath (Join-Path $repository ('build/anno117-mod-tool/delivery/'+$checksum)) -Encoding utf8
Copy-Item -LiteralPath (Join-Path $repository ('build/anno117-mod-tool/delivery/'+$name)),(Join-Path $repository ('build/anno117-mod-tool/delivery/'+$checksum)) -Destination $script:remoteFiles
& git -C $repository init -q
if($LASTEXITCODE -ne 0){throw 'Synthetisches Git-Repository konnte nicht angelegt werden.'}
& git -C $repository -c user.name=Test -c user.email=test@example.invalid add .
if($LASTEXITCODE -ne 0){throw 'Synthetische Eingaben konnten nicht vorgemerkt werden.'}
& git -C $repository -c user.name=Test -c user.email=test@example.invalid commit -qm 'Synthetischer Prüfstand'
if($LASTEXITCODE -ne 0){throw 'Synthetischer Git-Commit fehlt.'}
& git -C $repository tag anno117-mod-tool/v1.0
if($LASTEXITCODE -ne 0){throw 'Synthetischer Git-Tag fehlt.'}
$script:remoteCommit=(& git -C $repository rev-parse HEAD).Trim()
$expected=$script:remoteCommit
$checksumHash=(Get-FileHash -LiteralPath (Join-Path $script:remoteFiles $checksum)).Hash
$transportState=@{Commit=$expected;Files=$script:remoteFiles;ExeHash=$hash;ChecksumHash=$checksumHash}
$oldGh=Get-Item Function:\gh -ErrorAction SilentlyContinue
$stub={
    param([Parameter(ValueFromRemainingArguments=$true)][string[]]$Arguments)
    $global:LASTEXITCODE=0
    if($Arguments[0] -eq 'api'){
        if($Arguments[1] -like '*/releases/tags/*' -and $Arguments[1] -notmatch '%2F'){throw 'Bereichstag ist im Release-Pfad nicht URL-kodiert.'}
        if($Arguments[1] -like '*/git/ref/tags/*' -and $Arguments[1] -notmatch '%2F'){throw 'Bereichstag ist im Ref-Pfad nicht URL-kodiert.'}
        if($Arguments[1] -like '*/releases/tags/*'){return (@{tag_name='anno117-mod-tool/v1.0';draft=$false;prerelease=$false;assets=@(@{name='Anno117ModStudio-1.0-win-x64-Setup.exe';digest=('sha256:'+$transportState.ExeHash)},@{name='SHA256SUMS-1.0.txt';digest=('sha256:'+$transportState.ChecksumHash)})}|ConvertTo-Json -Depth 5)}
        if($Arguments[1] -like '*/git/ref/tags/*'){return (@{object=@{type='tag';sha=('a'*40)}}|ConvertTo-Json -Depth 5)}
        if($Arguments[1] -like '*/git/tags/*'){return (@{object=@{type='commit';sha=$transportState.Commit}}|ConvertTo-Json -Depth 5)}
    }
    if($Arguments[0] -eq 'release' -and $Arguments[1] -eq 'download'){
        $destination=$Arguments[[Array]::IndexOf($Arguments,'--dir')+1]
        foreach($file in Get-ChildItem -LiteralPath $transportState.Files -File){Copy-Item -LiteralPath $file.FullName -Destination $destination}
        return
    }
    throw 'Unerwarteter Aufruf des simulierten GitHub-Transports.'
}
Set-Item Function:\global:gh -Value $stub.GetNewClosure()
$publisher=Join-Path $repository 'project/anno117-mod-tool/tools/Publish-LocalRelease.ps1'
try {
    foreach($item in @($name,$checksum)){Move-WorkingItemToRecycleBin -LiteralPath (Join-Path $repository ('build/anno117-mod-tool/delivery/'+$item)) -Root $repository}
    $destination=Join-Path $temporary 'Ausgabe mit Umlauten äöü'
    & $publisher -Tag anno117-mod-tool/v1.0 -Repository example/test -DestinationDirectory $destination
    if((Get-FileHash -LiteralPath (Join-Path $destination $name)).Hash.ToLowerInvariant() -ne $hash){throw 'Gültige Veröffentlichungskopie fehlt.'}
    Write-Output 'OK: veröffentlichter Tag und beide Dateien werden vor der lokalen Ablage verglichen.'
    'Unabhängiger Bereich'|Set-Content -LiteralPath (Join-Path $repository 'anderer-bereich.txt')
    & git -C $repository add anderer-bereich.txt
    & git -C $repository -c user.name=Test -c user.email=test@example.invalid commit -qm 'Anderer Bereich'
    if($LASTEXITCODE -ne 0){throw 'Synthetischer Folgecommit fehlgeschlagen.'}
    & $publisher -Tag anno117-mod-tool/v1.0 -Repository example/test -DestinationDirectory (Join-Path $temporary 'other-area')
    if(-not(Test-Path -LiteralPath (Join-Path (Join-Path $temporary 'other-area') $name))){throw 'Unabhängiger Folgecommit blockiert den Export.'}
    Add-Content -LiteralPath (Join-Path $repository 'project/anno117-mod-tool/Anno117ModStudio/Anno117ModStudio.csproj') -Value '<!-- Geänderter Bereich -->'
    & git -C $repository add -- 'project/anno117-mod-tool/Anno117ModStudio/Anno117ModStudio.csproj'
    & git -C $repository -c user.name=Test -c user.email=test@example.invalid commit -qm 'Produktbereich geändert'
    if($LASTEXITCODE -ne 0){throw 'Synthetischer Produktcommit fehlgeschlagen.'}
    $rejected=$false
    try{& $publisher -Tag anno117-mod-tool/v1.0 -Repository example/test -DestinationDirectory (Join-Path $temporary 'other-area')}catch{$rejected=$true}
    if(-not $rejected){throw 'Änderung am Produktbereich wurde nicht abgelehnt.'}
    & git -C $repository checkout HEAD~1 -- 'project/anno117-mod-tool/Anno117ModStudio/Anno117ModStudio.csproj'
    & git -C $repository -c user.name=Test -c user.email=test@example.invalid commit -qm 'Produktstand wiederhergestellt'
    if($LASTEXITCODE -ne 0){throw 'Synthetische Wiederherstellung fehlgeschlagen.'}
    $originalBranch=(& git -C $repository branch --show-current).Trim()
    & git -C $repository checkout -q --orphan other-history
    & git -C $repository -c user.name=Test -c user.email=test@example.invalid commit -qm 'Unabhängige Historie'
    if($LASTEXITCODE -ne 0){throw 'Synthetische unabhängige Historie fehlgeschlagen.'}
    $rejected=$false
    try{& $publisher -Tag anno117-mod-tool/v1.0 -Repository example/test -DestinationDirectory (Join-Path $temporary 'unrelated-history')}catch{$rejected=$true}
    if(-not $rejected -or (Test-Path -LiteralPath (Join-Path $temporary 'unrelated-history'))){throw 'Bereichstag aus unabhängiger Historie wurde nicht abgelehnt.'}
    & git -C $repository checkout -q $originalBranch
    if($LASTEXITCODE -ne 0){throw 'Synthetischer Prüfzweig konnte nicht wiederhergestellt werden.'}
    $savedDigest=$transportState.ExeHash; $transportState.ExeHash=''
    $rejected=$false
    try{& $publisher -Tag anno117-mod-tool/v1.0 -Repository example/test -DestinationDirectory (Join-Path $temporary 'no-digest')}catch{$rejected=$true}
    if(-not $rejected){throw 'Fehlender GitHub-Digest wurde nicht abgelehnt.'}
    $transportState.ExeHash=$savedDigest
    $transportState.Commit='b'*40
    $rejected=$false
    try{& $publisher -Tag anno117-mod-tool/v1.0 -Repository example/test -DestinationDirectory (Join-Path $temporary 'wrong-commit')}catch{$rejected=$true}
    if(-not $rejected -or (Test-Path -LiteralPath (Join-Path $temporary 'wrong-commit'))){throw 'Abweichender GitHub-Commit wurde nicht sicher abgelehnt.'}
    Write-Output 'OK: abweichender GitHub-Commit verhindert die Ablage.'
    $transportState.Commit=$expected
    'Veränderte Datei'|Set-Content -LiteralPath (Join-Path $script:remoteFiles $name)
    $rejected=$false
    try{& $publisher -Tag anno117-mod-tool/v1.0 -Repository example/test -DestinationDirectory (Join-Path $temporary 'wrong-bytes')}catch{$rejected=$true}
    if(-not $rejected -or (Test-Path -LiteralPath (Join-Path $temporary 'wrong-bytes'))){throw 'Abweichende Release-Bytes wurden nicht sicher abgelehnt.'}
    Write-Output 'OK: abweichende veröffentlichte Bytes verhindern die Ablage.'
    'Nicht veröffentlichte Änderung'|Set-Content -LiteralPath (Join-Path $repository 'dirty.txt')
    $rejected=$false
    try{& $publisher -Tag anno117-mod-tool/v1.0 -Repository example/test -DestinationDirectory (Join-Path $temporary 'dirty-output')}catch{$rejected=$true}
    if(-not $rejected -or (Test-Path -LiteralPath (Join-Path $temporary 'dirty-output'))){throw 'Unveröffentlichte Änderungen wurden nicht sicher abgelehnt.'}
    Write-Output 'OK: geänderter Arbeitsstand verhindert die Ablage. Auslieferungsprüfungen einschließlich Bereichsänderungen und Digest mit simuliertem GitHub-Transport bestanden.'
} finally {
    if($oldGh){Set-Item Function:\global:gh -Value $oldGh.ScriptBlock}else{Remove-Item Function:\gh -ErrorAction SilentlyContinue}
    Move-WorkingItemToRecycleBin -LiteralPath $temporary -Root ([IO.Path]::GetTempPath())
}
