# Nur bekannte Dokumente und diese geprüften Abrufhilfen dürfen vom Tag abweichen.
function Test-ReleaseAreaState {
    param([string]$Root, [string]$Area, [string]$TagCommit)
    $rules = @{
        'anno117-mod-tool' = @{ Hash = 'bb7528ee7f4ac5fba21d3477e19c64acd05868f8'; Docs = @('UEBERBLICK.md', 'docs/Entwicklung.md') }
        'aoe-iv' = @{ Hash = '931270d756eea9a3403a8b043e88bdd1d8a6938b'; Docs = @('UEBERBLICK.md', 'docs/release.md') }
        'sims4-translate' = @{ Hash = 'b65002277223a2e6dd56c1397c7153cf0fef51cf'; Docs = @('UEBERBLICK.md') }
    }
    if (-not $rules.ContainsKey($Area)) { throw 'Unbekannter Produktbereich.' }
    $prefix = "project/$Area/"
    $helper = "${prefix}tools/Publish-LocalRelease.ps1"
    $changed = @(& git -C $Root diff --name-only --no-renames $TagCommit HEAD -- "project/$Area")
    if ($LASTEXITCODE -ne 0) { throw 'Produktänderungen konnten nicht geprüft werden.' }
    foreach ($path in $changed) {
        if ($path -ceq $helper) {
            $actual = (& git -C $Root rev-parse --verify "HEAD:$helper").Trim()
            if ($LASTEXITCODE -ne 0 -or $actual -cne $rules[$Area].Hash) { throw 'Die Abrufhilfe wurde seit der geprüften Fassung geändert.' }
            continue
        }
        $allowed = @($rules[$Area].Docs | ForEach-Object { "$prefix$_" })
        if ($path -cnotin $allowed) { throw 'Der Produktbereich hat sich seit dem Bereichstag geändert.' }
    }
}
