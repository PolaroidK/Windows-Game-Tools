[CmdletBinding()]
param([string]$OutputDirectory)

$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
. (Join-Path $PSScriptRoot 'WorkingFiles.ps1')
$payloadDirectory = Join-Path $repoRoot 'build\anno117-mod-tool\installer\payload'
$buildRoot = [IO.Path]::GetFullPath((Join-Path $repoRoot 'build\anno117-mod-tool'))
$fullPayloadDirectory = [IO.Path]::GetFullPath($payloadDirectory)
if (-not $fullPayloadDirectory.StartsWith($buildRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw "Der temporäre Buildpfad liegt außerhalb von build/: $fullPayloadDirectory"
}

$releaseDirectory = if($OutputDirectory){[IO.Path]::GetFullPath($OutputDirectory)}else{Join-Path $repoRoot 'build\anno117-mod-tool\delivery'}
if(-not $releaseDirectory.Equals((Join-Path $repoRoot 'build\anno117-mod-tool\delivery'),[StringComparison]::OrdinalIgnoreCase) -and -not $releaseDirectory.StartsWith($buildRoot+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Lokale Setup-Ausgaben müssen unter build/anno117-mod-tool/ liegen.'}
[xml]$product = Get-Content -LiteralPath (Join-Path $repoRoot 'project/anno117-mod-tool/Anno117ModStudio/Anno117ModStudio.csproj') -Raw -Encoding UTF8
$version = [string]$product.Project.PropertyGroup.Version
if ($version -notmatch '^\d+\.\d+$') { throw 'Ungültige Produktversion.' }
$setupName = "Anno117ModStudio-$version-win-x64-Setup.exe"
$checksumName = "SHA256SUMS-$version.txt"

if (Test-Path -LiteralPath $payloadDirectory) { Move-WorkingItemToRecycleBin -LiteralPath $payloadDirectory -Root $buildRoot }
New-Item -ItemType Directory -Path $payloadDirectory -Force | Out-Null

& dotnet publish (Join-Path $repoRoot 'project\anno117-mod-tool\Anno117ModStudio') -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false -o $payloadDirectory
if ($LASTEXITCODE -ne 0) { throw 'Das ModStudio-Setup konnte nicht erstellt werden.' }

New-Item -ItemType Directory -Path $releaseDirectory -Force | Out-Null
$setupPath = Join-Path $payloadDirectory 'Anno117ModStudio.exe'
Copy-Item -LiteralPath $setupPath -Destination (Join-Path $releaseDirectory $setupName) -Force
$hash = (Get-FileHash -LiteralPath (Join-Path $releaseDirectory $setupName) -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash  $setupName" | Set-Content -LiteralPath (Join-Path $releaseDirectory $checksumName) -Encoding utf8
Write-Output "Setup erstellt: $(Join-Path $releaseDirectory $setupName)"
Write-Output "Prüfsumme erstellt: $(Join-Path $releaseDirectory $checksumName)"
