$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$testResults = Join-Path $repositoryRoot 'build\aoe-iv\TestResults'
Push-Location $PSScriptRoot
try {
    [xml]$project = Get-Content -LiteralPath .\AoE4-Cheat-Tasten\AoE4-Cheat-Tasten.csproj -Raw
    $version = $project.SelectSingleNode('/Project/PropertyGroup/Version').InnerText
    if ($version -notmatch '^1\.[0-9]+$') { throw 'Öffentliche Versionen müssen dem Schema 1.X entsprechen, zum Beispiel 1.2.' }


    dotnet build .\AoE4-Cheat-Tasten.slnx -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Der Release-Build ist fehlgeschlagen.' }
    dotnet test .\AoE4-Cheat-Tasten.Tests\AoE4-Cheat-Tasten.Tests.csproj -c Release --no-build --logger trx --results-directory $testResults
    if ($LASTEXITCODE -ne 0) { throw 'Die Core-Tests sind fehlgeschlagen.' }
    & (Join-Path $PSScriptRoot 'Capture-Ui.ps1')
    dotnet publish .\AoE4-Cheat-Tasten\AoE4-Cheat-Tasten.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o ..\..\build\aoe-iv\AoE4-Cheat-Tasten
    if ($LASTEXITCODE -ne 0) { throw 'Die Veröffentlichung ist fehlgeschlagen.' }
    $programVersion = (Get-Item -LiteralPath ..\..\build\aoe-iv\AoE4-Cheat-Tasten\AoE4-Cheats.exe).VersionInfo.ProductVersion.Trim()
    if ($programVersion -ne $version) { throw 'Die veröffentlichte EXE hat eine abweichende öffentliche Versionsnummer.' }

    $candidates = @(
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
        (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
        (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')
    )
    $compiler = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if (-not $compiler) { throw 'Inno Setup 6.3 oder neuer wird für das Setup benötigt.' }
    & $compiler ("/DAppVersion=" + $version) .\AoE4-Cheat-Tasten\installer.iss
    if ($LASTEXITCODE -ne 0) { throw 'Das Windows-Setup konnte nicht erstellt werden.' }
    $setupVersion = (Get-Item -LiteralPath ..\..\build\aoe-iv\delivery\AoE4-Cheats-Setup.exe).VersionInfo.ProductVersion.Trim()
    if ($setupVersion -ne $version) { throw 'Das Setup hat eine abweichende öffentliche Versionsnummer.' }
    Write-Output "Fertig: $(Join-Path $repositoryRoot 'build\aoe-iv\delivery\AoE4-Cheats-Setup.exe') (Version $version)"
}
finally { Pop-Location }
