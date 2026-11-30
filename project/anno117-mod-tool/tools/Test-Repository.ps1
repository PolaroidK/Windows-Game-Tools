[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$rulesFile=Join-Path $root 'agent-rules.json'
$raw=Get-Content -LiteralPath $rulesFile -Raw -Encoding utf8
$document=[System.Text.Json.JsonDocument]::Parse($raw)
function Test-UniqueKeys($Node){
    if($Node.ValueKind -eq [System.Text.Json.JsonValueKind]::Object){
        $keys=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        foreach($property in $Node.EnumerateObject()){
            if(-not $keys.Add($property.Name)){throw "Doppelter JSON-Schlüssel: $($property.Name)"}
            Test-UniqueKeys $property.Value
        }
    }elseif($Node.ValueKind -eq [System.Text.Json.JsonValueKind]::Array){foreach($item in $Node.EnumerateArray()){Test-UniqueKeys $item}}
}
try{Test-UniqueKeys $document.RootElement}finally{$document.Dispose()}
$rules=$raw|ConvertFrom-Json -Depth 100
if($rules.schema_version -ne 1 -or $rules.standard_source.version -ne $rules.common_standard.version -or $rules.standard_source.sha256 -notmatch '^[a-f0-9]{64}$'){throw 'Ungültige lokale Regelstruktur oder Herkunft.'}
if((Get-Content -LiteralPath (Join-Path $root 'AGENTS.md') -Raw -Encoding utf8).Trim() -ne $rules.common_standard.prompt.agent_instructions.entry_file.content){throw 'Agenteneinstieg stimmt nicht mit dem lokalen Standard überein.'}
$scopes=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach($area in @($rules.repository_rules)+@($rules.area_rules)){
    if($area.scope -ne '.' -and ($area.scope -notmatch '^[A-Za-z0-9_.-]+(?:/[A-Za-z0-9_.-]+)*$' -or @($area.scope.Split('/')|Where-Object {$_ -eq '..'}).Count)){throw 'Ungültiger Regelbereich.'}
    if(-not $scopes.Add($area.scope)){throw 'Doppelter Regelbereich.'}
    if($area.includes_descendants -isnot [bool] -or $area.sections -isnot [array]){throw 'Regelbereich besitzt nicht den vorgeschriebenen Aufbau.'}
}
$files=[Collections.Generic.List[IO.FileInfo]]::new()
function Read-OwnFiles([string]$Directory){
    foreach($item in Get-ChildItem -LiteralPath $Directory -Force){
        if($item.Name -in @('.git','build','dist','bin','obj','.vs')){continue}
        if($item.LinkType){throw "Unerwartete Verknüpfung im eigenen Bestand: $($item.Name)"}
        if($item.PSIsContainer){Read-OwnFiles $item.FullName}else{$files.Add($item)}
    }
}
Read-OwnFiles $root
if(@($files|Where-Object {$_.Name -match '^readme(?:\.|$)'}).Count -ne 1){throw 'Genau eine eigene README.md ist erforderlich.'}
if(@($files|Where-Object {$_.Name -match '^AGENTS(?:\.override)?\.md$'}).Count -ne 1 -or ($files.Name -contains 'agents-rules.json')){throw 'Konkurrierende Agentenanweisungen gefunden.'}
foreach($file in $files|Where-Object Extension -eq '.md'){
    $markdown = Get-Content -LiteralPath $file.FullName -Raw -Encoding utf8
    $markdown = [regex]::Replace($markdown, '(?s)```.*?```|`[^`]*`', '')
    foreach($match in [regex]::Matches($markdown,'!?\[[^\]]*\]\(([^\s)]+)(?:\s+"[^"]*")?\)')){
        $target=$match.Groups[1].Value.Split('#')[0]
        if(-not $target -or $target -match '^[a-z]+:'){continue}
        if(-not(Test-Path -LiteralPath (Join-Path $file.DirectoryName ([Uri]::UnescapeDataString($target))))){throw "Defekter Markdown-Verweis in $($file.Name): $target"}
    }
}
$project=[xml](Get-Content -LiteralPath (Join-Path $root 'project/anno117-mod-tool/Anno117ModStudio/Anno117ModStudio.csproj') -Raw)
$version=[string]$project.Project.PropertyGroup.Version
if($version -notmatch '^\d+\.\d+$' -or $project.Project.PropertyGroup.InformationalVersion -ne $version -or $project.Project.PropertyGroup.FileVersion -ne ($version + '.0.0')){throw 'Produkt- und Dateiversion sind nicht aufeinander abgestimmt.'}
foreach($file in $files|Where-Object Extension -eq '.ps1'){
    $tokens=$null;$errors=$null
    [Management.Automation.Language.Parser]::ParseFile($file.FullName,[ref]$tokens,[ref]$errors)|Out-Null
    if($errors.Count){throw "PowerShell-Syntaxfehler in $($file.Name): $($errors[0].Message)"}
}
Write-Output 'Repository geprüft: vollständiger lokaler Regelaufbau, eindeutige Einstiege, Verweise, PowerShell und Produktversion.'
