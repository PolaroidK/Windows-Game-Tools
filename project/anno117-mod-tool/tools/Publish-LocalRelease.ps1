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
$areaTags = @(& git -C $repoRoot tag --points-at HEAD --list 'anno117-mod-tool/v*')
if ($LASTEXITCODE -ne 0 -or $areaTags.Count -ne 1) { throw 'HEAD benötigt genau einen Anno-117-Bereichstag.' }
$resolvedTag = $areaTags[0]
if ($Tag -and $Tag -ne $resolvedTag) {
    throw "HEAD steht auf $resolvedTag, nicht auf dem angegebenen Tag $Tag."
}
if ($resolvedTag -notmatch '^anno117-mod-tool/v(?<version>\d+\.\d+)$') {
    throw "Der Release-Tag hat kein erlaubtes X.Y-Format: $resolvedTag"
}

$dirtyFiles = @(& git -C $repoRoot status --porcelain --untracked-files=normal)
if ($LASTEXITCODE -ne 0) {
    throw 'Der Git-Arbeitsstand konnte nicht geprüft werden.'
}
if ($dirtyFiles.Count -gt 0) {
    throw 'Der Git-Arbeitsstand ist nicht sauber. Erst veröffentlichte Dateien eines sauberen Release-Tags ablegen.'
}

$version = $Matches.version
$exeName = "Anno117ModStudio-$version-win-x64-Setup.exe"
$checksumName = "SHA256SUMS-$version.txt"
$exePath = Join-Path $repoRoot (Join-Path 'build/anno117-mod-tool/delivery' $exeName)
$checksumPath = Join-Path $repoRoot (Join-Path 'build/anno117-mod-tool/delivery' $checksumName)
foreach ($requiredPath in @($exePath, $checksumPath)) {
    if (-not (Test-Path -LiteralPath $requiredPath -PathType Leaf)) {
        throw "Release-Datei fehlt: $requiredPath"
    }
}

$exeLine = Get-Content -LiteralPath $checksumPath -Encoding utf8 | Where-Object { $_ -match ('\s' + [regex]::Escape($exeName) + '$') } | Select-Object -First 1
if (-not $exeLine -or $exeLine -notmatch '^(?<hash>[0-9a-fA-F]{64})\s+') {
    throw "Die Prüfsummendatei enthält keinen gültigen SHA-256-Eintrag für $exeName."
}
$expectedHash = $Matches.hash.ToLowerInvariant()
$actualHash = (Get-FileHash -LiteralPath $exePath -Algorithm SHA256).Hash.ToLowerInvariant()
if ($actualHash -ne $expectedHash) {
    throw "Die Prüfsumme des Windows-Setups stimmt nicht mit $checksumName überein."
}

$documents = [Environment]::GetFolderPath('MyDocuments')
$destination = if($DestinationDirectory){[IO.Path]::GetFullPath($DestinationDirectory)}else{Join-Path $documents 'Releases\Windows\Anno117-Mod-Tool'}
if(-not $Repository){
    $remote=(& git -C $repoRoot remote get-url origin).Trim()
    if($remote -notmatch '^(?:https://github\.com/|git@github\.com:)(?<repository>[^/]+/[^/]+?)(?:\.git)?$'){throw 'GitHub-Repository ausdrücklich über -Repository angeben.'}
    $Repository=$Matches.repository
}
$versionXml=[xml](Get-Content -LiteralPath (Join-Path $repoRoot 'project/anno117-mod-tool/Anno117ModStudio/Anno117ModStudio.csproj') -Raw)
if($versionXml.Project.PropertyGroup.Version -ne $version){throw 'Produktversion und Versionstag weichen ab.'}
$releaseJson=& gh api "repos/$Repository/releases/tags/$resolvedTag"
if($LASTEXITCODE -ne 0){throw 'GitHub-Release kann nicht geprüft werden; gh-Anmeldung und Repository-Rechte prüfen.'}
$release=$releaseJson|ConvertFrom-Json
$tagJson=& gh api "repos/$Repository/git/ref/tags/$resolvedTag"
if($LASTEXITCODE -ne 0){throw 'GitHub-Versionstag kann nicht geprüft werden.'}
$object=($tagJson|ConvertFrom-Json).object
while($object.type -eq 'tag'){
    $details=& gh api "repos/$Repository/git/tags/$($object.sha)"
    if($LASTEXITCODE -ne 0){throw 'Annotierter GitHub-Tag kann nicht aufgelöst werden.'}
    $object=($details|ConvertFrom-Json).object
}
$head=(& git -C $repoRoot rev-parse HEAD).Trim()
if($object.type -ne 'commit' -or $object.sha -ne $head){throw 'GitHub-Tag und lokaler Quellcommit weichen ab.'}
$temporary=Join-Path $repoRoot ('build/anno117-mod-tool/release-verification-'+[guid]::NewGuid().ToString('N'))
try {
    New-Item -ItemType Directory -Path $temporary -Force|Out-Null
    & gh release download $resolvedTag --repo $Repository --pattern $exeName --pattern $checksumName --dir $temporary
    if($LASTEXITCODE -ne 0){throw 'Veröffentlichte Auslieferungsdateien konnten nicht geladen werden.'}
    foreach($name in @($exeName,$checksumName)){
        $local=Join-Path $repoRoot ('build/anno117-mod-tool/delivery/'+$name)
        $download=Join-Path $temporary $name
        if((Get-FileHash -LiteralPath $local -Algorithm SHA256).Hash -ne (Get-FileHash -LiteralPath $download -Algorithm SHA256).Hash){throw "GitHub-Auslieferung weicht ab: $name"}
    }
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
