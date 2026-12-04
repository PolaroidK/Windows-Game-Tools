# Gemeinsame Entwicklung

Diese Anleitung beschreibt, was alle Bereiche gemeinsam nutzen: Werkzeuge, Stammprüfung, Teststufen,
Workflows, Secrets und den Release-Ablauf. Bauen und Prüfen der einzelnen Programme stehen in
`project/<bereich>/docs/ENTWICKLUNG.md`.

## Voraussetzungen

- Windows x64 mit dem .NET-SDK nach der `global.json` des jeweiligen Bereichs (.NET 10)
- PowerShell 7 für die Teststufen und die Installer-Abnahme (Bausteine `dotnet-tests` und `windows-release`)
- Python 3.11 oder neuer für Stammprüfung, Testauswahl und Release-Werkzeuge
- Node.js 24 für die Artefaktbereinigung und das Kopfbild

Das WiX-Toolset kommt als NuGet-Paket `WixToolset.Sdk`; eine lokale WiX-Installation ist nicht nötig. Weitere
Werkzeuge nennt die Anleitung des jeweiligen Bereichs.

## Einrichtung

Jeder Bereich unter `project/<bereich>/` ist eigenständig: Projektmappe `<Produkt>.slnx`, `global.json`,
`Directory.Build.props` mit der Produktversion und genau ein WiX-Projekt `installer/<Produkt>.Installer.wixproj`.
Gebaut wird im Bereichsordner, damit dessen `global.json` das SDK festlegt. Alle Ausgaben landen unter
`build/<bereich>/`.

## Aufbau

| Ort | Inhalt |
| --- | --- |
| `project/anno117-mod-tool/` | Anno 117 Mod Studio mit Quellen, Tests, Installer, Dokumentation und `testplan.json` |
| `project/aoe-iv/` | AoE4-Cheats mit Quellen, Tests, Installer, Dokumentation und `testplan.json` |
| `project/sims4-translate/` | Sims4-Translate mit Quellen, Tests, Installer, Dokumentation und `testplan.json` |
| `project/tools/` | Gemeinsame Werkzeuge und Bausteine mit ihren Tests; `bausteine.json` führt ihre Stände |
| `project/docs/` | Diese Anleitung |
| `project/assets/` | Kopfbild der README (`header.png`) mit seiner Quelle `header.svg` |
| `.github/workflows/` | Prüf- und Release-Workflows je Bereich sowie die gemeinsamen Workflows |

## Bauen

```powershell
# Jeweils im Bereichsordner bauen, damit dessen global.json das SDK festlegt.
Push-Location project/anno117-mod-tool; dotnet build installer/Anno117ModStudio.Installer.wixproj -c Release --no-incremental -o ../../build/anno117-mod-tool/delivery; Pop-Location
Push-Location project/aoe-iv; dotnet build installer/AoE4Cheats.Installer.wixproj -c Release --no-incremental -o ../../build/aoe-iv/delivery; Pop-Location
Push-Location project/sims4-translate; dotnet build installer/Sims4Translate.Installer.wixproj -c Release --no-incremental -o ../../build/sims4-translate/delivery; Pop-Location
```

Jedes WiX-Projekt veröffentlicht die Anwendung eigenständig für win-x64 und erzeugt eine unsignierte MSI;
installiert wird für alle Benutzer nach `%ProgramFiles%\Solvex\<Produkt>`.

## Prüfen

### Stammprüfung

```powershell
python -B project/tools/check_repository.py
python -B -m unittest discover -s project/tools -p "test_*.py"
node --test project/tools/*.test.cjs
```

Die gemeinsame Stammprüfung (Baustein `stammpruefung`) prüft Regeldatei, Standardversion und Abschnittsaufbau,
den Dateikatalog, Pflichtdokumente, Dokumentnamen und Abschnittsfolgen, Release-Notes, Tags, Markdown-Links, den
Workflowkatalog samt Pfadfiltern und Action-Pins sowie die Stände aller Bausteine in `project/tools/bausteine.json`.
Eine benannte Abweichung nimmt genau den Befund aus, dessen Schlüsselpfad sie nennt und dessen Pfad sie aufführt.

### Teststufen

```powershell
pwsh project/tools/dotnet-tests/Test-Stufen.ps1 -Bereich <bereich> -Stufe <1-4> [-Alle]
```

| Stufe | xUnit-Kategorie | Lauf |
| --- | --- | --- |
| 1 – Grundlagen | `Grundlagen` | jeder Prüflauf |
| 2 – Grundtest | `Grundtest` | jeder Prüflauf |
| 3 – Funktionstests | `Funktion:<einheit>` | bei Änderung der Einheit laut `testplan.json`, mit `-Alle` alle |
| 4 – Abnahme | `Abnahme` und Installer-Abnahme der MSI | Release-Weg |

Testprojekte sind `tests/*/*.csproj` des Bereichs; jeder Test trägt genau eine Kategorie als
`[Trait("Category", …)]`. Stufe 3 wählt die Einheiten mit `select_tests.py` gegen den Stand aus `TEST_BASIS`
(ohne diese Variable gegen `origin/main`); ein nicht auflösbarer Stand wählt alle Einheiten. Stufe 4 führt die
Abnahme-Tests aus und danach die Installer-Abnahme: Sie baut eine ältere und die aktuelle MSI; Installation,
Update und Deinstallation laufen nur auf einem wegwerfbaren GitHub-Runner, lokal endet die Stufe nach dem Bau.
Testausgaben liegen unter `build/<bereich>/tests/` und werden direkt gelöscht.

### Gemeinsame Bausteine

Apps-Normal ist das führende Repository aller gemeinsamen Bausteine; dieses Repository hält bytegleiche Kopien.
`project/tools/bausteine.json` führt je Baustein das führende Repository und jede Datei mit dem SHA-256 ihres
Stands. Die Stammprüfung schlägt fehl, sobald eine Datei davon abweicht.

- `check_repository.py` (Baustein `stammpruefung`): Stammprüfung.
- `dotnet-tests/Test-Stufen.ps1` mit `Test-DotnetStufen.ps1` (Baustein `dotnet-tests`): Teststufen der
  .NET-Programme; `Test-DotnetStufen.ps1` prüft ihn an einem synthetischen xUnit-Projekt.
- `windows-release/Test-WindowsInstaller.ps1` mit `Test-WindowsInstallerProbe.ps1` (Baustein `windows-release`):
  Installer-Abnahme der MSI; die Probe prüft sie an einem synthetischen MSI-Produkt.
- `select_tests.py` (Baustein `testauswahl`): pfadbezogene Auswahl der Funktionstests über `testplan.json`.
- `release_state.py` (Baustein `release-stand`): prüft Bereichstag, Versionsstelle und erste Zeile von
  `docs/RELEASE_NOTES.md`.
- `release_assets.py` (Baustein `release-abgleich`): gleicht nach dem Veröffentlichen die Assets des
  GitHub-Release mit der gebauten MSI ab.
- `cleanup-artifacts.cjs` (Baustein `artefaktbereinigung`): entfernt die kurzlebigen Actions-Artefakte der
  Release-Läufe.
- `render-header.mjs` (Baustein `kopfbild`): erzeugt das Kopfbild, siehe [Vorschau](#vorschau).

Der wiederverwendbare Prüfablauf `.github/workflows/repository-dotnet-check.yml` führt die Stufen 1 bis 3 eines
Bereichs aus; die Prüfwege der Bereiche rufen ihn mit dem Bereichsnamen auf.

## Vorschau

Das Kopfbild der README `project/assets/header.png` entsteht aus `project/assets/header.svg`; die Produktlogos
bindet die Quelle direkt aus den Bereichen ein. Aufruf aus dem Repository-Stamm:

```powershell
npm ci --prefix project/tools/kopfbild
node project/tools/kopfbild/render-header.mjs
```

Der Baustein rendert mit Microsoft Edge headless über Playwright aus dem ersten versionierten `package.json` mit
Playwright-Abhängigkeit, dessen Pakete installiert sind. Dieses Repository führt kein solches npm-Paket; ohne
installiertes Playwright bricht der Aufruf mit einem Hinweis ab.

Die Vorschaubilder der Programme erzeugen die Oberflächentests der Bereiche; die Bereichsdatei
`docs/VORSCHAU.md` nennt jeweils den Aufruf.

## Version und Release

Die Produktversion steht je Bereich in `Directory.Build.props`. Öffentliche Versionen haben das Format X.Y. Der
Bereichstag lautet `<bereich>/v<Version>` und muss auf den geprüften Versionscommit zeigen. Ein Tag-Push
veröffentlicht nichts.

Der Release-Weg `<bereich>-release.yml` wird manuell auf dem Bereichstag gestartet („Use workflow from“: Tag
`<bereich>/v<Version>`, Eingabe `tag` mit demselben Wert). Er

1. prüft mit `release_state.py --release`, dass Tag, Versionsstelle und die erste Zeile von
   `docs/RELEASE_NOTES.md` zusammenpassen,
2. führt danach parallel den Prüfweg des Bereichs per `workflow_call` vollständig aus,
3. führt ebenfalls parallel Stufe 4 mit der Installer-Abnahme aus und stellt die dort geprüfte MSI zur
   Auslieferung zusammen.

Ohne `publish=true` endet er dort als Abnahmelauf. Nur mit `publish=true` und erst, wenn alle Jobs grün sind,
erstellt ein eigener Job mit `contents: write` den GitHub-Release mit `docs/RELEASE_NOTES.md` als Text und der
MSI; vorhandene Releases werden nicht überschrieben. Danach gleicht derselbe Job die Assets mit
`release_assets.py` ab. Ältere Fassungen der Release-Notes stehen in `CHANGELOG.md`.

Releases werden nur auf GitHub gebaut und veröffentlicht. Die Releases-Ablage unter
`Dokumente/Releases/Windows/<Produkt>/` füllt ausschließlich Brieftaube aus den veröffentlichten GitHub-Releases;
kein Skript und kein Workflow dieses Repositorys legt dort etwas ab.

## CI

| Bereich | Prüfung | Release |
| --- | --- | --- |
| Anno 117 Mod Studio | `anno117-mod-tool-check.yml` | `anno117-mod-tool-release.yml` |
| AoE4-Cheats | `aoe-iv-check.yml` | `aoe-iv-release.yml` |
| Sims4-Translate | `sims4-translate-check.yml` | `sims4-translate-release.yml` |

Die Prüfwege laufen bei jedem Push auf einen Branch und bei Pull Requests mit den Pfaden ihres Bereichs, außerdem
manuell und per `workflow_call`, und führen über `repository-dotnet-check.yml` die Stufen 1 bis 3 aus. Für das
ganze Repository:

- `repository-check.yml`: Stammprüfung und Tests der gemeinsamen Werkzeuge einschließlich der Windows-Bausteine,
  bei jedem Push und Pull Request.
- `repository-artifact-cleanup.yml`: räumt nach jedem Release-Lauf dessen Artefakte auf.

Prüfwege verwenden `contents: read`.

### Secrets und Variablen

Die Windows-Builds benötigen keine Repository-Secrets oder -Variablen; Releases nutzen nur das automatische
`GITHUB_TOKEN`. Die Regeln und produktbezogenen Auslieferungsverträge stehen in
[agent-rules.json](../../agent-rules.json).
