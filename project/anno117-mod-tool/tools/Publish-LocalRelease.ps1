[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [Parameter()]
    [string]$Tag,
    [string]$DestinationDirectory,
    [string]$Repository
)

$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
. (Join-Path $PSScriptRoot 'WorkingFiles.ps1')
$dirtyFiles = @(& git -C $repoRoot status --porcelain --untracked-files=normal)
if ($LASTEXITCODE -ne 0 -or $dirtyFiles.Count) { throw 'Ein sauberer Git-Arbeitsstand ist erforderlich.' }
[xml]$versionXml = Get-Content -LiteralPath (Join-Path $repoRoot 'project/anno117-mod-tool/Anno117ModStudio/Anno117ModStudio.csproj') -Raw
$version = [string]$versionXml.Project.PropertyGroup.Version
if ($version -notmatch '^\d+\.\d+$') { throw 'Eine Produktversion im Format X.Y fehlt.' }
$resolvedTag = "anno117-mod-tool/v$version"
if ($Tag -and $Tag -cne $resolvedTag) { throw 'Produktversion und angegebener Tag weichen ab.' }
$tagCommit = (& git -C $repoRoot rev-parse --verify "${resolvedTag}^{commit}" 2>$null).Trim()
if ($LASTEXITCODE -ne 0 -or $tagCommit -notmatch '^[a-f0-9]{40}$') { throw 'Der zur Produktversion passende Bereichstag fehlt.' }
& git -C $repoRoot merge-base --is-ancestor $tagCommit HEAD
if ($LASTEXITCODE -ne 0) { throw 'Der Bereichstag liegt nicht in der Historie des Arbeitsstands.' }
& git -C $repoRoot diff --quiet $tagCommit HEAD -- 'project/anno117-mod-tool'
if ($LASTEXITCODE -ne 0) { throw 'Der Produktbereich hat sich seit dem Bereichstag geändert.' }

$exeName = "Anno117ModStudio-$version-win-x64-Setup.exe"
$checksumName = "SHA256SUMS-$version.txt"
$documents = [Environment]::GetFolderPath('MyDocuments')
$destination = if($DestinationDirectory){[IO.Path]::GetFullPath($DestinationDirectory)}else{Join-Path $documents 'Releases\Windows\Anno117-Mod-Tool'}
if((Test-Path -LiteralPath $destination) -and (Get-Item -LiteralPath $destination -Force).LinkType){throw 'Ein verknüpftes Auslieferungsziel ist nicht zulässig.'}
if(-not $Repository){
    $remote=(& git -C $repoRoot remote get-url origin).Trim()
    if($remote -notmatch '^(?:https://github\.com/|git@github\.com:)(?<repository>[^/]+/[^/]+?)(?:\.git)?$'){throw 'GitHub-Repository ausdrücklich über -Repository angeben.'}
    $Repository=$Matches.repository
}
if($Repository -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$'){throw 'Ungültiger GitHub-Repositoryname.'}
$encodedTag=[uri]::EscapeDataString($resolvedTag)
$releaseJson=& gh api "repos/$Repository/releases/tags/$encodedTag"
if($LASTEXITCODE -ne 0){throw 'GitHub-Release kann nicht geprüft werden; gh-Anmeldung und Repository-Rechte prüfen.'}
$release=$releaseJson|ConvertFrom-Json
$assetNames=@($release.assets | ForEach-Object { $_.name })
if($release.draft -or $release.prerelease -or $assetNames.Count -ne 2 -or @($assetNames | Where-Object { $_ -ceq $exeName }).Count -ne 1 -or @($assetNames | Where-Object { $_ -ceq $checksumName }).Count -ne 1){throw 'Erwarteter fertiger Release mit Setup und Prüfsumme fehlt.'}
$tagJson=& gh api "repos/$Repository/git/ref/tags/$encodedTag"
if($LASTEXITCODE -ne 0){throw 'GitHub-Versionstag kann nicht geprüft werden.'}
$object=($tagJson|ConvertFrom-Json).object
for($depth=0; $depth -lt 5 -and $object.type -eq 'tag'; $depth++){
    $details=& gh api "repos/$Repository/git/tags/$($object.sha)"
    if($LASTEXITCODE -ne 0){throw 'Annotierter GitHub-Tag kann nicht aufgelöst werden.'}
    $object=($details|ConvertFrom-Json).object
}
if($object.type -ne 'commit' -or $object.sha -cne $tagCommit){throw 'GitHub-Tag und lokaler Quellcommit weichen ab.'}
if($WhatIfPreference){[void]$PSCmdlet.ShouldProcess($destination,"Release $resolvedTag digestgeprüft ablegen");return}
$temporary=Join-Path $repoRoot ('build/anno117-mod-tool/release-verification-'+[guid]::NewGuid().ToString('N'))
try {
    New-Item -ItemType Directory -Path $temporary -Force|Out-Null
    & gh release download $resolvedTag --repo $Repository --pattern $exeName --pattern $checksumName --dir $temporary
    if($LASTEXITCODE -ne 0){throw 'Veröffentlichte Auslieferungsdateien konnten nicht geladen werden.'}
    foreach($name in @($exeName,$checksumName)){
        $asset=@($release.assets | Where-Object { $_.name -ceq $name })[0]
        $digest=[string]$asset.digest
        if($digest -notmatch '^sha256:(?<hash>[a-fA-F0-9]{64})$'){throw "GitHub-SHA-256-Digest fehlt: $name"}
        $download=Join-Path $temporary $name
        if((Get-FileHash -LiteralPath $download -Algorithm SHA256).Hash -ine $Matches.hash){throw "GitHub-Digest stimmt nicht: $name"}
    }
    $exePath=Join-Path $temporary $exeName
    $checksumPath=Join-Path $temporary $checksumName
    $exeLine=Get-Content -LiteralPath $checksumPath -Encoding utf8 | Where-Object { $_ -match ('\s' + [regex]::Escape($exeName) + '$') } | Select-Object -First 1
    if(-not $exeLine -or $exeLine -notmatch '^(?<hash>[0-9a-fA-F]{64})\s+' -or (Get-FileHash -LiteralPath $exePath).Hash -ine $Matches.hash){throw 'Veröffentlichte Prüfsumme passt nicht zum Setup.'}
    if ($PSCmdlet.ShouldProcess($destination, "Release $resolvedTag ablegen")) {
        New-Item -ItemType Directory -Path $destination -Force|Out-Null
        foreach($sourcePath in @($exePath,$checksumPath)){
            $targetPath=Join-Path $destination ([IO.Path]::GetFileName($sourcePath))
            if(Test-Path -LiteralPath $targetPath){Move-WorkingItemToRecycleBin -LiteralPath $targetPath -Root $destination}
            Copy-Item -LiteralPath $sourcePath -Destination $targetPath
            if((Get-FileHash -LiteralPath $sourcePath).Hash -ne (Get-FileHash -LiteralPath $targetPath).Hash){throw "Auslieferungskopie weicht ab: $targetPath"}
            Write-Output "Abgelegt und gegen GitHub geprüft: $targetPath"
        }
    }
} finally {Move-WorkingItemToRecycleBin -LiteralPath $temporary -Root (Join-Path $repoRoot 'build/anno117-mod-tool')}
