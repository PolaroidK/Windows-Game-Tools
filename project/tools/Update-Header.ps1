#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
function Get-ImageData([string]$relativePath) {
    $path = Join-Path $root $relativePath
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Produktlogo fehlt: $relativePath" }
    return 'data:image/png;base64,' + [Convert]::ToBase64String([IO.File]::ReadAllBytes($path))
}
$anno = Get-ImageData 'project/anno117-mod-tool/assets/app-icon.png'
$aoe = Get-ImageData 'project/aoe-iv/src/AoE4-Cheat-Tasten/Assets/App.png'
$sims = Get-ImageData 'project/sims4-translate/assets/sims4-translate.png'
$svg = @"
<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="1400" height="420" viewBox="0 0 1400 420" role="img" aria-labelledby="title desc">
  <title id="title">Windows-Game-Tools</title>
  <desc id="desc">Die echten Produktlogos von Anno 117 Mod Studio, AoE4-Cheats und Sims4-Translate.</desc>
  <defs>
    <linearGradient id="background" x1="0" y1="0" x2="1" y2="1"><stop stop-color="#0a1427"/><stop offset="1" stop-color="#1a2c3c"/></linearGradient>
    <linearGradient id="gold" x1="0" y1="0" x2="1" y2="0"><stop stop-color="#e0ab53"/><stop offset="1" stop-color="#fae3aa"/></linearGradient>
  </defs>
  <rect width="1400" height="420" rx="24" fill="url(#background)"/>
  <path d="M0 367 L580 230 M230 420 L700 260 M775 0 L1400 0" fill="none" stroke="#d7ac67" stroke-opacity=".08" stroke-width="2"/>
  <rect x="55" y="60" width="76" height="5" rx="2.5" fill="url(#gold)"/>
  <text x="55" y="98" font-family="Segoe UI,Arial,sans-serif" font-size="19" font-weight="700" letter-spacing="3" fill="#dbb571">WINDOWS · SPIELE &amp; MODS</text>
  <text x="52" y="167" font-family="Segoe UI,Arial,sans-serif" font-size="61" font-weight="700" fill="#f8f6ef">Windows</text>
  <text x="52" y="236" font-family="Segoe UI,Arial,sans-serif" font-size="61" font-weight="700" fill="#f8f6ef">Game-Tools</text>
  <text x="55" y="293" font-family="Segoe UI,Arial,sans-serif" font-size="25" fill="#b9c9d5">Drei Werkzeuge für Spiele und Mods</text>
  <text x="55" y="334" font-family="Segoe UI,Arial,sans-serif" font-size="17" fill="#d5b987">ENTWERFEN   ·   SPIELEN   ·   ÜBERSETZEN</text>
  <g fill="#f7f6f1" font-family="Segoe UI,Arial,sans-serif" text-anchor="middle">
    <rect x="625" y="61" width="224" height="299" rx="19" fill="#ffffff" fill-opacity=".055" stroke="#e5c27c" stroke-opacity=".28"/>
    <rect x="865" y="61" width="224" height="299" rx="19" fill="#ffffff" fill-opacity=".055" stroke="#e5c27c" stroke-opacity=".28"/>
    <rect x="1105" y="61" width="224" height="299" rx="19" fill="#ffffff" fill-opacity=".055" stroke="#e5c27c" stroke-opacity=".28"/>
    <image x="657" y="86" width="160" height="160" preserveAspectRatio="xMidYMid meet" xlink:href="$anno"/>
    <image x="897" y="86" width="160" height="160" preserveAspectRatio="xMidYMid meet" xlink:href="$aoe"/>
    <image x="1137" y="86" width="160" height="160" preserveAspectRatio="xMidYMid meet" xlink:href="$sims"/>
    <text x="737" y="286" font-size="21" font-weight="700">Anno 117</text>
    <text x="737" y="313" font-size="18" fill="#c9d4db">Mod Studio</text>
    <text x="977" y="290" font-size="21" font-weight="700">AoE4-Cheats</text>
    <text x="1217" y="290" font-size="20" font-weight="700">Sims4-Translate</text>
  </g>
</svg>
"@
$renderer = Get-Command magick -ErrorAction SilentlyContinue
if (-not $renderer) { throw 'Für die Header-Erzeugung wird ImageMagick benötigt.' }
$buildRoot = Join-Path $root 'build/header'
New-Item -ItemType Directory -Path $buildRoot -Force | Out-Null
$temp = Join-Path $buildRoot ('header-' + [Guid]::NewGuid().ToString('N') + '.svg')
$output = Join-Path $root 'project/docs/header.png'
try {
    [IO.File]::WriteAllText($temp, $svg, [Text.UTF8Encoding]::new($false))
    & $renderer.Source -background none -density 96 $temp -depth 8 -strip $output
    if ($LASTEXITCODE -ne 0) { throw 'Header konnte nicht gerendert werden.' }
} finally {
    # Die temporäre SVG ist eine reine Werkzeugausgabe unter build/ und wird direkt gelöscht.
    if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp -Force }
}
Write-Output 'Header aus den drei Produktlogos erstellt.'
