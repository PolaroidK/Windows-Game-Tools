#requires -Version 7.0
[CmdletBinding()]
param([string]$StandardSourcePath)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
foreach($name in @('project','build/sims4-translate','build/sims4-translate/delivery')) { if (-not (Test-Path -LiteralPath (Join-Path $root $name))) { New-Item -ItemType Directory -Path (Join-Path $root $name) -Force | Out-Null } }
foreach($name in @('project/sims4-translate/src/Sims4Translate/Sims4Translate.csproj','project/sims4-translate/src/Sims4Translate.Core/Sims4Translate.Core.csproj','project/sims4-translate/data/Deutsch_Master.dct','project/sims4-translate/assets/sims4-translate-source.png','project/sims4-translate/installer/Sims4-Translate.iss','README.md','AGENTS.md')) { if (-not (Test-Path -LiteralPath (Join-Path $root $name))) { throw "Fehlende Projekteingabe: $name" } }
$forbidden=Get-ChildItem -LiteralPath (Join-Path $root 'project/sims4-translate') -Recurse -Force -File | Where-Object { $_.Extension -in @('.py','.pyc','.spec','.zip') -or $_.Name -in @('settings.ini','config.ini','package_state.json','recent_work.json') }
if ($forbidden) { throw ('Unerwartete Altlasten oder persönliche Daten: '+($forbidden.FullName -join ', ')) }
function Assert-UniqueJsonKeys($Element) {
    if($Element.ValueKind -eq 'Object'){
        $names=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        foreach($property in $Element.EnumerateObject()){
            if(-not $names.Add($property.Name)){throw "Doppelter JSON-Schlüssel: $($property.Name)"}
            Assert-UniqueJsonKeys $property.Value
        }
    } elseif($Element.ValueKind -eq 'Array'){foreach($item in $Element.EnumerateArray()){Assert-UniqueJsonKeys $item}}
}
function Assert-Sections($Sections) {
    if($Sections -isnot [array]){throw 'Regelabschnitte müssen Listen sein.'}
    foreach($section in $Sections){
        if($section.title -isnot [string] -or $section.content -isnot [array] -or @($section.content|Where-Object {$_ -isnot [string]}).Count){throw 'Ungültiger Regelabschnitt.'}
        Assert-Sections $section.sections
    }
}
$rulesPath=Join-Path $root 'agent-rules.json'
$document=[Text.Json.JsonDocument]::Parse([IO.File]::ReadAllText($rulesPath))
try { Assert-UniqueJsonKeys $document.RootElement } finally {$document.Dispose()}
$rules=Get-Content -LiteralPath $rulesPath -Raw|ConvertFrom-Json -AsHashtable
if($rules.schema_version -ne 1 -or $rules.repository_rules.scope -ne '.' -or $rules.repository_rules.includes_descendants -isnot [bool] -or -not $rules.repository_rules.includes_descendants -or $rules.area_rules -isnot [array]){throw 'Ungültiger Regelaufbau.'}
if($rules.standard_source.file_name -ne 'Standards für Github.json' -or $rules.standard_source.version -ne $rules.common_standard.version -or $rules.standard_source.sha256 -cnotmatch '^[a-f0-9]{64}$'){throw 'Inkonsistente Standardherkunft.'}
Assert-Sections $rules.repository_rules.sections
$scopes=[Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
foreach($area in $rules.area_rules){
    if($area.scope -notmatch '^[A-Za-z0-9_-]+(?:/[A-Za-z0-9_.-]+)*/?$' -or $area.scope.Split('/') -contains '..' -or -not $scopes.Add($area.scope.TrimEnd('/')) -or $area.includes_descendants -isnot [bool]){throw 'Ungültiger oder doppelter Regelbereich.'}
    Assert-Sections $area.sections
}
if($StandardSourcePath){
    $source=Get-Content -LiteralPath $StandardSourcePath -Raw|ConvertFrom-Json -AsHashtable
    if(($source|ConvertTo-Json -Depth 100 -Compress) -cne ($rules.common_standard|ConvertTo-Json -Depth 100 -Compress) -or (Get-FileHash -LiteralPath $StandardSourcePath).Hash -ine $rules.standard_source.sha256){throw 'Lokaler Standard und beauftragte Quelle weichen ab.'}
}
$entry=$rules.common_standard.prompt.agent_instructions.entry_file.content
if((Get-Content (Join-Path $root 'AGENTS.md') -Raw).Trim() -cne $entry){throw 'AGENTS.md benötigt die vollständige Leseanweisung.'}
$entries=@(Get-ChildItem -LiteralPath $root -File -Filter 'AGENTS*.md')+@(Get-ChildItem -LiteralPath (Join-Path $root 'project/sims4-translate') -Recurse -File -Filter 'AGENTS*.md')
if($entries.Count -ne 1 -or (Test-Path (Join-Path $root 'agents-rules.json')) -or (Test-Path (Join-Path $root 'docs'))){throw 'Veralteter oder doppelter Regel-/Dokumentationspfad.'}
foreach($markdown in @((Get-Item (Join-Path $root 'README.md')))+@(Get-ChildItem (Join-Path $root 'project/sims4-translate/docs') -Recurse -File -Filter '*.md')){
    $text=Get-Content -LiteralPath $markdown.FullName -Raw
    $targets=@([regex]::Matches($text,'\]\(([^)#\s]+)(?:#[^)]*)?\)')|ForEach-Object {$_.Groups[1].Value})
    if($markdown.Name -eq 'README.md'){$targets+=@([regex]::Matches($text,'src="([^"]+)"')|ForEach-Object {$_.Groups[1].Value})}
    foreach($target in $targets){
        if($target -match '^(?:[a-z]+:|#)'){continue}
        if(-not (Test-Path -LiteralPath (Join-Path $markdown.DirectoryName ([Uri]::UnescapeDataString($target))))){throw "Dokumentationsziel fehlt in $($markdown.Name): $target"}
    }
}
Write-Host 'Struktur, lokale Agentenregeln, Dokumentationsziele und Trennung persönlicher Daten geprüft.'
