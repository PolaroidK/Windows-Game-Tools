# Entwicklung und Builds

## Voraussetzungen

Windows x64 mit Git, .NET-10-SDK und PowerShell 7. Für Restore ist Zugriff auf die
NuGet-Paketquellen erforderlich; darüber kommt auch das WiX-Toolset
(`WixToolset.Sdk` 6.0.2) für das MSI. Ein separat installierter Installer-Compiler
wird nicht benötigt.

## Einrichtung

```powershell
cd Windows-Game-Tools
```

Das private Ursprungsrepository benötigt eine GitHub-Zugriffsberechtigung.
Nach dem Klonen sind keine persönlichen Konfigurationsdateien, privaten Schlüssel
oder GitHub-Secrets nötig. Es gibt keine Submodule, Git-LFS-Inhalte oder separat
zu beschaffenden Produktressourcen. `dotnet build` stellt die deklarierten NuGet-Pakete
wieder her; die genaue Testpaketversion steht im Testprojekt.

Nach dem Build die Entwicklungsfassung ausdrücklich öffnen:

```powershell
.\build\aoe-iv\bin\AoE4-Cheat-Tasten\Release\net10.0-windows\win-x64\AoE4-Cheats.exe --show
```

Dieser normale App-Start verwendet das persönliche Profil und übernimmt dabei
einen vorhandenen Datenordner der Version 1.0. Für Prüfungen stattdessen den
isolierten Oberflächentests aus [VORSCHAU.md](VORSCHAU.md) verwenden. Der Build allein
startet keine produktive App und installiert nichts.

## Aufbau

| Ort | Inhalt |
| --- | --- |
| `project/aoe-iv/AoE4Cheats.slnx` | Projektmappe aller .NET-Projekte des Bereichs |
| `project/aoe-iv/src/AoE4-Cheat-Tasten/` | Anwendung mit Kernbibliothek `Core/` und Assets |
| `project/aoe-iv/installer/` | WiX-Projekt des MSI (`Package.wxs`, `AoE4Cheats.Installer.wixproj`) |
| `project/aoe-iv/tests/AoE4-Cheat-Tasten.Tests/` | xUnit-Tests des Core und Abnahme-Test des MSI |
| `project/aoe-iv/tests/AoE4-Cheat-Tasten.UiTests/` | xUnit-Tests für UI, Tray, Overlay, Autostart und Vorschauaufnahmen |
| `project/aoe-iv/testplan.json` | Funktionseinheiten der Teststufe 3 |
| `project/aoe-iv/docs/` | Bedienung, Architektur, Vorschau, Release-Notes |
| `build/aoe-iv/bin/<Projekt>/`, `build/aoe-iv/obj/<Projekt>/` | .NET- und WiX-Zwischenstände |
| `build/aoe-iv/tests/` | Prüfordner der Tests, werden direkt gelöscht |
| `build/aoe-iv/delivery/AoE4-Cheats-<Version>.msi` | Fertiges Installationspaket |

`Directory.Build.props` unter `project/aoe-iv/` gilt für alle Projekte einschließlich
des WiX-Projekts, enthält die Versionsstelle, Hersteller und Produktdaten und
verhindert vermischte Zwischenordner. Die technische Struktur und die Kennung
`de.solvex.aoe4cheats` beschreibt [ARCHITEKTUR.md](ARCHITEKTUR.md).

Die veröffentlichte EXE enthält die .NET-Laufzeit. EXE und MSI werden gegenwärtig
ohne Authenticode-Signierung gebaut; es sind keine privaten Schlüssel, Passwörter
oder Maintainer-Secrets erforderlich. Das MSI übernimmt `docs/BEDIENUNG.md` unter
dem bestehenden installierten Namen `README.md` sowie `THIRD_PARTY_NOTICES.md` und
die Lizenztexte aus `licenses/` (Ordner `Lizenzen`). Persönliche JSON-Dateien oder
Logs sind kein Bestandteil des Pakets.

## Bauen

Alle folgenden Befehle gelten vom Repository-Hauptordner aus:

```powershell
dotnet build .\project\aoe-iv\AoE4Cheats.slnx -c Release
dotnet build .\project\aoe-iv\installer\AoE4Cheats.Installer.wixproj -c Release --no-incremental -o .\build\aoe-iv\delivery
```

Der Build installiert nichts und verändert keine persönlichen Einstellungen oder
Autostart-Einträge.

Das WiX-Projekt veröffentlicht die Anwendung selbst (eigenständige Ein-Datei-EXE
für win-x64) und verpackt sie. `--no-incremental` ist nötig, weil geänderte
Anwendungsquellen keine Eingabe des WiX-Projekts sind. `-p:Version=<Version>`
setzt nur die Paketversion; die Anwendung behält ihre Version aus
`Directory.Build.props`.

## Prüfen

```powershell
pwsh project/tools/dotnet-tests/Test-Stufen.ps1 -Bereich aoe-iv -Stufe 1
pwsh project/tools/dotnet-tests/Test-Stufen.ps1 -Bereich aoe-iv -Stufe 2
pwsh project/tools/dotnet-tests/Test-Stufen.ps1 -Bereich aoe-iv -Stufe 3 -Alle
pwsh project/tools/dotnet-tests/Test-Stufen.ps1 -Bereich aoe-iv -Stufe 4
```

Geprüft wird mit den xUnit-Projekten `tests/AoE4-Cheat-Tasten.Tests` und
`tests/AoE4-Cheat-Tasten.UiTests` über den Baustein `dotnet-tests`
([gemeinsame Entwicklung](../../docs/ENTWICKLUNG.md)). Stufe 1 (`Grundlagen`) prüft
die Übernahme des Datenordners, Stufe 2 (`Grundtest`) eine Cheat-Eingabe per
Tastenkürzel und das Speichern und Neuladen geänderter Einstellungen. Stufe 3 führt
die Einheiten aus `testplan.json` aus: `cheats`, `tastenkuerzel`, `overlay`,
`einstellungen`, `start` und `oberflaeche`; ohne `-Alle` nur die seit `TEST_BASIS`
beziehungsweise `origin/main` geänderten. Stufe 4 baut im Abnahme-Test das MSI, prüft
Name, Versionsschema 1.X und die Version der verpackten Anwendung und führt danach die
Installer-Abnahme aus.

Die Core-Tests verwenden den plattformunabhängigen Core und Test-Doubles für
Spielerkennung und Eingabe. Sie bedienen kein laufendes Spiel und verändern
keinen Autostart. Geprüft werden unter anderem Katalog, Hotkeys, Migration,
Einstellungen, Sicherung, Übernahme des Datenordners der Version 1.0,
Overlay-Zustand, Warteschlange, Fokusverlust und Abbruch. Die isolierten
Oberflächentests ([VORSCHAU.md](VORSCHAU.md)) prüfen zusätzlich die Umstellung
früherer Autostart-Werte auf die neue Kennung in einem eigenen Testschlüssel.

Die Installer-Abnahme des Bausteins windows-release (Stufe 4) baut das MSI in einer
älteren und der aktuellen Version und prüft auf einem GitHub-Runner Installation,
Update mit genau einem Eintrag unter „Installierte Apps“ und Deinstallation.
Lokal baut sie nur und bricht danach bewusst ab; installiert wird nur auf dem Runner.
Core-Tests bestätigen weder die tatsächliche Chat-Annahme im Spiel noch alle
spielabhängigen Eingabepausen. Ungeprüfte Spiel- und UI-Abläufe nicht als bestanden
ausgeben.

### Abnahme

- [ ] Installation des MSI über eine bestehende Installation des früheren Setups: genau ein Eintrag „AoE4-Cheats“ unter „Installierte Apps“, Programm unter `%ProgramFiles%\Solvex\AoE4-Cheats`, alter Ordner `%ProgramFiles%\AoE4-Cheats` entfernt.
- [ ] Erster Start nach der Übernahme: eigene Belegungen und Einstellungen vorhanden, Datenordner liegt unter `%LOCALAPPDATA%\de.solvex.aoe4cheats`, der alte Ordner ist verschwunden.
- [ ] Ein vorher eingeschalteter Autostart startet die App nach der Anmeldung im Infobereich; unter `Run` steht nur noch `de.solvex.aoe4cheats`.
- [ ] Startmenüeintrag öffnet das Hauptfenster; Fenstertitel und Info zeigen die neue Version.
- [ ] Update auf eine spätere Version erhält Belegungen und Autostart-Wahl.
- [ ] Ein Cheat in einer echten Partie mit aktivierten Cheats wird vollständig eingegeben.
- [ ] Deinstallation entfernt Programm, Startmenüeintrag und Autostart; persönliche Daten bleiben erhalten.

## Vorschau

Aufnahme und Prüfung der Bilder in `docs/screenshots/` beschreibt [VORSCHAU.md](VORSCHAU.md).

## Version und Release

AoE4-Cheats wird unabhängig von den anderen Produkten dieses Repositories versioniert.
Die Versionsstelle ist `<Version>` in `project/aoe-iv/Directory.Build.props`; der
zugehörige Bereichstag lautet `aoe-iv/v<Version>`. Der Text des aktuellen Releases
steht in [RELEASE_NOTES.md](RELEASE_NOTES.md), ältere Fassungen in
[CHANGELOG.md](../CHANGELOG.md).

Ein Tag-Push veröffentlicht nichts. Der Release-Weg `aoe-iv-release.yml` wird manuell
auf dem bestehenden Bereichstag gestartet (Eingabe `tag` mit demselben Wert). Er prüft
Tag, Versionsstelle und erste Zeile der Release-Notes mit `project/tools/release_state.py`,
führt parallel den Prüfweg `aoe-iv-check.yml` aus, führt Stufe 4 aus, baut dabei das
MSI mit der Installer-Abnahme und prüft Installation, Update und Deinstallation. Nur mit
`publish=true` und wenn alle Jobs grün sind, legt er den GitHub-Release
„AoE4-Cheats <Version>“ mit `docs/RELEASE_NOTES.md` und `AoE4-Cheats-<Version>.msi`
an; vorhandene Releases werden nicht überschrieben.

Die Releases-Ablage unter `<Dokumente>/Releases` füllt ausschließlich Brieftaube
aus dem veröffentlichten GitHub-Release; Werkzeuge und Workflows dieses Repositorys
legen dort nichts ab, lokale Builds bleiben unter `build/`.

## CI

`aoe-iv-check.yml` läuft bei jedem Push und Pull Request mit Änderungen unter
`project/aoe-iv/`, an den Teststufen oder an der Installer-Abnahme. Er ruft den
gemeinsamen Prüfablauf `repository-dotnet-check.yml` auf, der auf einem Windows-Runner
die Stufen 1 bis 3 ausführt; Stufe 3 wählt die Einheiten nach der Änderung gegen den
vorherigen Stand. Die Installer-Abnahme läuft als Stufe 4 im Release-Weg. Der Prüfweg
lädt keine Dateien hoch.

- [Projektregeln](../../../AGENTS.md)
- [Offizielle .NET-Dokumentation zur Ein-Datei-Veröffentlichung](https://learn.microsoft.com/en-us/dotnet/core/deploying/single-file/overview)
