$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'WorkingFiles.ps1')
$temporary=Join-Path ([IO.Path]::GetTempPath()) ('AoE4-ReleaseChecks-'+[guid]::NewGuid().ToString('N'))
$repository=Join-Path $temporary 'repository'
$script:remoteFiles=Join-Path $temporary 'remote-files'
$name='AoE4-Cheats-Setup.exe'
$area=Join-Path $repository 'project/aoe-iv'
$delivery=Join-Path $repository 'build/aoe-iv/delivery'
New-Item -ItemType Directory -Path (Join-Path $area 'tools'),(Join-Path $area 'AoE4-Cheat-Tasten'),$delivery,$script:remoteFiles -Force|Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Publish-LocalRelease.ps1'),(Join-Path $PSScriptRoot 'WorkingFiles.ps1') -Destination (Join-Path $area 'tools')
'<Project><PropertyGroup><Version>1.0</Version></PropertyGroup></Project>'|Set-Content -LiteralPath (Join-Path $area 'AoE4-Cheat-Tasten/AoE4-Cheat-Tasten.csproj')
'/build/'|Set-Content -LiteralPath (Join-Path $repository '.gitignore')
'Synthetische Setup-Datei'|Set-Content -LiteralPath (Join-Path $delivery $name) -Encoding utf8
$hash=(Get-FileHash -LiteralPath (Join-Path $delivery $name)).Hash
Copy-Item -LiteralPath (Join-Path $delivery $name) -Destination $script:remoteFiles
& git -C $repository init -q
& git -C $repository -c user.name=Test -c user.email=test@example.invalid add .
& git -C $repository -c user.name=Test -c user.email=test@example.invalid commit -qm 'Synthetischer Prüfstand'
if($LASTEXITCODE -ne 0){throw 'Synthetischer Git-Commit fehlt.'}
& git -C $repository tag aoe-iv/v1.0
if($LASTEXITCODE -ne 0){throw 'Synthetischer Versionstag fehlt.'}
$expected=(& git -C $repository rev-parse HEAD).Trim()
$transportState=@{Commit=$expected;Files=$script:remoteFiles;Name=$name;Hash=$hash}
$oldGh=Get-Item Function:\gh -ErrorAction SilentlyContinue
$stub={
    param([Parameter(ValueFromRemainingArguments=$true)][string[]]$Arguments)
    $global:LASTEXITCODE=0
    if($Arguments[0] -eq 'api'){
        if($Arguments[1] -like '*/releases/tags/*' -and $Arguments[1] -notmatch '%2F'){throw 'Bereichstag ist im Release-Pfad nicht URL-kodiert.'}
        if($Arguments[1] -like '*/git/ref/tags/*' -and $Arguments[1] -notmatch '%2F'){throw 'Bereichstag ist im Ref-Pfad nicht URL-kodiert.'}
        if($Arguments[1] -like '*/releases/tags/*'){return (@{draft=$false;prerelease=$false;assets=@(@{name=$transportState.Name;digest=('sha256:'+$transportState.Hash)})}|ConvertTo-Json -Depth 4)}
        if($Arguments[1] -like '*/git/ref/tags/*'){return (@{object=@{type='tag';sha=('a'*40)}}|ConvertTo-Json)}
        if($Arguments[1] -like '*/git/tags/*'){return (@{object=@{type='commit';sha=$transportState.Commit}}|ConvertTo-Json)}
    }
    if($Arguments[0] -eq 'release' -and $Arguments[1] -eq 'download'){
        $destination=$Arguments[[Array]::IndexOf($Arguments,'--dir')+1]
        Copy-Item -LiteralPath (Join-Path $transportState.Files $transportState.Name) -Destination $destination
        return
    }
    throw 'Unerwarteter Aufruf des simulierten GitHub-Transports.'
}
Set-Item Function:\global:gh -Value $stub.GetNewClosure()
$publisher=Join-Path $area 'tools/Publish-LocalRelease.ps1'
try {
    Move-WorkingItemToRecycleBin -LiteralPath (Join-Path $delivery $name) -Root $repository
    $destination=Join-Path $temporary 'Ausgabe mit Umlauten äöü'
    & $publisher -Repository example/test -DestinationDirectory $destination
    if((Get-FileHash -LiteralPath (Join-Path $destination $name)).Hash -ne $hash){throw 'Gültige Veröffentlichungskopie fehlt.'}
    'Unabhängiger Bereich'|Set-Content -LiteralPath (Join-Path $repository 'anderer-bereich.txt')
    & git -C $repository add anderer-bereich.txt
    & git -C $repository -c user.name=Test -c user.email=test@example.invalid commit -qm 'Anderer Bereich'
    if($LASTEXITCODE -ne 0){throw 'Synthetischer Folgecommit fehlgeschlagen.'}
    & $publisher -Repository example/test -DestinationDirectory (Join-Path $temporary 'other-area')
    if(-not(Test-Path -LiteralPath (Join-Path (Join-Path $temporary 'other-area') $name))){throw 'Unabhängiger Folgecommit blockiert den Export.'}
    Add-Content -LiteralPath (Join-Path $repository 'project/aoe-iv/AoE4-Cheat-Tasten/AoE4-Cheat-Tasten.csproj') -Value '<!-- Geänderter Bereich -->'
    & git -C $repository add -- 'project/aoe-iv/AoE4-Cheat-Tasten/AoE4-Cheat-Tasten.csproj'
    & git -C $repository -c user.name=Test -c user.email=test@example.invalid commit -qm 'Produktbereich geändert'
    if($LASTEXITCODE -ne 0){throw 'Synthetischer Produktcommit fehlgeschlagen.'}
    $rejected=$false
    try{& $publisher -Repository example/test -DestinationDirectory (Join-Path $temporary 'other-area')}catch{$rejected=$true}
    if(-not $rejected){throw 'Änderung am Produktbereich wurde nicht abgelehnt.'}
    & git -C $repository checkout HEAD~1 -- 'project/aoe-iv/AoE4-Cheat-Tasten/AoE4-Cheat-Tasten.csproj'
    & git -C $repository -c user.name=Test -c user.email=test@example.invalid commit -qm 'Produktstand wiederhergestellt'
    if($LASTEXITCODE -ne 0){throw 'Synthetische Wiederherstellung fehlgeschlagen.'}
    $originalBranch=(& git -C $repository branch --show-current).Trim()
    & git -C $repository checkout -q --orphan other-history
    & git -C $repository -c user.name=Test -c user.email=test@example.invalid commit -qm 'Unabhängige Historie'
    if($LASTEXITCODE -ne 0){throw 'Synthetische unabhängige Historie fehlgeschlagen.'}
    $rejected=$false
    try{& $publisher -Repository example/test -DestinationDirectory (Join-Path $temporary 'unrelated-history')}catch{$rejected=$true}
    if(-not $rejected -or (Test-Path -LiteralPath (Join-Path $temporary 'unrelated-history'))){throw 'Bereichstag aus unabhängiger Historie wurde nicht abgelehnt.'}
    & git -C $repository checkout -q $originalBranch
    if($LASTEXITCODE -ne 0){throw 'Synthetischer Prüfzweig konnte nicht wiederhergestellt werden.'}
    $savedDigest=$transportState.Hash; $transportState.Hash=''
    $rejected=$false
    try{& $publisher -Repository example/test -DestinationDirectory (Join-Path $temporary 'no-digest')}catch{$rejected=$true}
    if(-not $rejected){throw 'Fehlender GitHub-Digest wurde nicht abgelehnt.'}
    $transportState.Hash=$savedDigest
    $transportState.Commit='b'*40
    $rejected=$false
    try{& $publisher -Repository example/test -DestinationDirectory (Join-Path $temporary 'wrong-commit')}catch{$rejected=$true}
    if(-not $rejected -or (Test-Path -LiteralPath (Join-Path $temporary 'wrong-commit'))){throw 'Fremder GitHub-Commit wurde nicht abgelehnt.'}
    $transportState.Commit=$expected
    'Veränderte Datei'|Set-Content -LiteralPath (Join-Path $script:remoteFiles $name)
    $rejected=$false
    try{& $publisher -Repository example/test -DestinationDirectory (Join-Path $temporary 'wrong-bytes')}catch{$rejected=$true}
    if(-not $rejected -or (Test-Path -LiteralPath (Join-Path $temporary 'wrong-bytes'))){throw 'Abweichende Release-Bytes wurden nicht abgelehnt.'}
    'Nicht veröffentlichte Änderung'|Set-Content -LiteralPath (Join-Path $repository 'dirty.txt')
    $rejected=$false
    try{& $publisher -Repository example/test -DestinationDirectory (Join-Path $temporary 'dirty-output')}catch{$rejected=$true}
    if(-not $rejected -or (Test-Path -LiteralPath (Join-Path $temporary 'dirty-output'))){throw 'Geänderter Arbeitsstand wurde nicht abgelehnt.'}
    Write-Output 'Auslieferungsprüfungen einschließlich Bereichsänderungen und Digest mit simuliertem GitHub-Transport bestanden.'
} finally {
    if($oldGh){Set-Item Function:\global:gh -Value $oldGh.ScriptBlock}else{Remove-Item Function:\gh -ErrorAction SilentlyContinue}
    Move-WorkingItemToRecycleBin -LiteralPath $temporary -Root ([IO.Path]::GetTempPath())
}
