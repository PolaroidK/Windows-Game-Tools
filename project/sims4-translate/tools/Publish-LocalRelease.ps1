#requires -Version 7.0
[CmdletBinding(SupportsShouldProcess)]
param([string]$DestinationDirectory,[string]$Repository)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
. "$PSScriptRoot/WorkingFiles.ps1"
$dirty=@(& git -C $root status --porcelain --untracked-files=normal)
if($LASTEXITCODE -ne 0 -or $dirty.Count){throw 'Nur einen sauberen veröffentlichten Release-Stand ablegen.'}
$properties=[xml](Get-Content (Join-Path $root 'project/sims4-translate/Directory.Build.props') -Raw)
$version=[string]$properties.Project.PropertyGroup.Version
if($version -notmatch '^\d+\.\d+$'){throw 'Eine Produktversion im Format X.Y fehlt.'}
$tag="sims4-translate/v$version"
$tagCommit=(& git -C $root rev-parse --verify "${tag}^{commit}" 2>$null).Trim()
if($LASTEXITCODE -ne 0 -or $tagCommit -notmatch '^[a-f0-9]{40}$'){throw 'Der zur Produktversion passende Bereichstag fehlt.'}
& git -C $root merge-base --is-ancestor $tagCommit HEAD
if($LASTEXITCODE -ne 0){throw 'Der Bereichstag liegt nicht in der Historie des Arbeitsstands.'}
& git -C $root diff --quiet $tagCommit HEAD -- 'project/sims4-translate'
if($LASTEXITCODE -ne 0){throw 'Der Produktbereich hat sich seit dem Bereichstag geändert.'}
$name="Sims4-Translate-Setup-$version.exe"
if(-not $Repository){
    $remote=(& git -C $root remote get-url origin).Trim()
    if($LASTEXITCODE -ne 0 -or $remote -notmatch '^(?:https://github\.com/|git@github\.com:)([^/]+/[^/]+?)(?:\.git)?$'){throw 'GitHub-Repository über -Repository angeben.'}
    $Repository=$Matches[1]
}
if($Repository -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$'){throw 'Ungültiger GitHub-Repositoryname.'}
$encodedTag=[uri]::EscapeDataString($tag)
$json=& gh api "repos/$Repository/releases/tags/$encodedTag"
if($LASTEXITCODE -ne 0){throw 'GitHub-Release nicht abrufbar; Anmeldung und Rechte prüfen.'}
$release=$json|ConvertFrom-Json
if($release.draft -or $release.prerelease -or @($release.assets).Count -ne 1 -or $release.assets[0].name -cne $name){throw 'Erwartetes fertiges Release mit genau einer Setup-EXE fehlt.'}
$digest=[string]$release.assets[0].digest
if($digest -notmatch '^sha256:(?<hash>[a-fA-F0-9]{64})$'){throw 'GitHub-SHA-256-Digest des Setups fehlt.'}
$expectedHash=$Matches.hash
$json=& gh api "repos/$Repository/git/ref/tags/$encodedTag"
if($LASTEXITCODE -ne 0){throw 'GitHub-Versionstag nicht abrufbar.'}
$object=($json|ConvertFrom-Json).object
for($depth=0; $depth -lt 5 -and $object.type -eq 'tag'; $depth++){
    $json=& gh api "repos/$Repository/git/tags/$($object.sha)"
    if($LASTEXITCODE -ne 0){throw 'Annotierter Tag nicht auflösbar.'}
    $object=($json|ConvertFrom-Json).object
}
if($object.type -ne 'commit' -or $object.sha -cne $tagCommit){throw 'GitHub-Tag und lokaler Quellstand weichen ab.'}
$destination=if($DestinationDirectory){[IO.Path]::GetFullPath($DestinationDirectory)}else{Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Releases/Windows/Sims4-Translate'}
if((Test-Path -LiteralPath $destination) -and (Get-Item -LiteralPath $destination -Force).LinkType){throw 'Ein verknüpftes Auslieferungsziel ist nicht zulässig.'}
if((Test-Path -LiteralPath $destination) -and @(Get-ChildItem -LiteralPath $destination -Force|Where-Object Name -ne $name).Count){throw 'Unerwartete Dateien in der Releaseablage; zuerst gezielt prüfen.'}
if($WhatIfPreference){[void]$PSCmdlet.ShouldProcess($destination,"GitHub-Bytes prüfen und Release $tag ablegen");return}
$temporary=Join-Path $root ('build/sims4-translate/release-verification-'+[guid]::NewGuid().ToString('N'))
try {
    New-Item -ItemType Directory -Path $temporary -Force|Out-Null
    & gh release download $tag --repo $Repository --pattern $name --dir $temporary
    if($LASTEXITCODE -ne 0){throw 'Veröffentlichtes Setup nicht herunterladbar.'}
    $download=Join-Path $temporary $name
    $hash=(Get-FileHash -LiteralPath $download -Algorithm SHA256).Hash
    if($hash -ine $expectedHash){throw 'Heruntergeladenes Setup weicht vom GitHub-Digest ab.'}
    if($PSCmdlet.ShouldProcess($destination,"Bytegeprüftes Release $tag ablegen")){
        New-Item -ItemType Directory -Path $destination -Force|Out-Null
        $target=Join-Path $destination $name
        if(Test-Path -LiteralPath $target){Move-WorkingItemToRecycleBin -LiteralPath $target -Root $destination}
        Copy-Item -LiteralPath $download -Destination $target
        if((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash -ne $hash){throw 'Releasekopie weicht ab.'}
        Write-Host "Gegen GitHub geprüft und abgelegt: $target"
    }
} finally {Move-WorkingItemToRecycleBin -LiteralPath $temporary -Root (Join-Path $root 'build/sims4-translate')}
