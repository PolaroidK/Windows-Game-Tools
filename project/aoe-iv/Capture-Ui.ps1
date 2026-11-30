param([string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $repositoryRoot 'build\aoe-iv\ui-preview' }
$capturePath = [System.IO.Path]::GetFullPath($OutputDirectory)
$stagingPath = Join-Path $repositoryRoot ('build\aoe-iv\ui-capture-' + [guid]::NewGuid().ToString('N'))
dotnet run --project (Join-Path $PSScriptRoot 'tools\UiPreview\UiPreview.csproj') -c Release -- $stagingPath
if ($LASTEXITCODE -ne 0) { throw 'Die isolierte UI-Aufnahme oder Layoutprüfung ist fehlgeschlagen.' }
New-Item -ItemType Directory -Path $capturePath -Force | Out-Null
Get-ChildItem -LiteralPath $stagingPath -Filter '*.png' -File | ForEach-Object {
    Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $capturePath $_.Name) -Force
}
Write-Output "Vollständige neue Aufnahmen übernommen: $capturePath"
