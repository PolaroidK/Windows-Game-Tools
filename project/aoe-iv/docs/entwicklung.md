# Entwicklung und Builds

## Voraussetzungen

Windows x64 mit Git, .NET-10-SDK und Inno Setup 6.3 oder neuer.
Für die gesonderten Artefaktprüfungen wird Node.js mit `node --test` benötigt
(lokal geprüft mit Node.js 24). Für Restore ist Zugriff
auf die NuGet-Paketquellen erforderlich. Der vollständige Build benötigt Inno
Setup; reine Core-Tests benötigen den Installer-Compiler nicht.

## Frischer Klon und Entwicklungsstart

```powershell
cd Windows-Game-Tools
```

Das private Ursprungsrepository benötigt eine GitHub-Zugriffsberechtigung.
Nach dem Klonen sind keine persönlichen Konfigurationsdateien, privaten Schlüssel
oder GitHub-Secrets nötig. Es gibt keine Submodule, Git-LFS-Inhalte oder separat
zu beschaffenden Produktressourcen. `dotnet build` stellt die deklarierten NuGet-Pakete
wieder her; die genaue Testpaketversion steht im Testprojekt.

Nach dem vollständigen Build die Entwicklungsfassung ausdrücklich öffnen:

```powershell
.\build\aoe-iv\bin\AoE4-Cheat-Tasten\Release\net10.0-windows\win-x64\AoE4-Cheats.exe --show
```

Dieser normale App-Start verwendet das persönliche Profil. Für Prüfungen stattdessen
den unten beschriebenen isolierten Aufnahmeweg verwenden. Der Build allein startet
keine produktive App und installiert nichts.

## Vollständiger Build

Alle folgenden Befehle gelten vom Repository-Hauptordner aus:

```powershell
.\project\aoe-iv\Build.ps1
```

Das Skript bestimmt seine Pfade über `$PSScriptRoot`; der Aufruf über einen
absoluten Pfad funktioniert deshalb auch aus einem anderen Arbeitsordner.
Es prüft Versionen, baut die Lösung, führt die Core- und UI-Prüfungen aus, veröffentlicht
die eigenständige EXE und erstellt anschließend den Installer. Es führt das
Setup nicht aus und verändert keine persönlichen Einstellungen oder Autostart-Einträge.

Der Inno-Compiler wird unter `%LOCALAPPDATA%\Programs\Inno Setup 6`,
`%ProgramFiles(x86)%\Inno Setup 6` oder `%ProgramFiles%\Inno Setup 6` gesucht.

## Einzelschritte

```powershell
dotnet restore .\project\aoe-iv\AoE4-Cheat-Tasten.slnx
dotnet build .\project\aoe-iv\AoE4-Cheat-Tasten.slnx -c Release --no-restore
dotnet test .\project\aoe-iv\AoE4-Cheat-Tasten.Tests\AoE4-Cheat-Tasten.Tests.csproj -c Release --no-build --logger trx --results-directory .\build\aoe-iv\TestResults
dotnet publish .\project\aoe-iv\AoE4-Cheat-Tasten\AoE4-Cheat-Tasten.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o .\build\aoe-iv\AoE4-Cheat-Tasten
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" .\project\aoe-iv\AoE4-Cheat-Tasten\installer.iss
```

Bei einer systemweiten Inno-Installation den letzten Compilerpfad entsprechend
anpassen oder das vollständige Buildskript verwenden.

## Ausgabeorte

| Bereich | Inhalt |
| --- | --- |
| `project/aoe-iv/` | Anwendung, Core, Tests, Assets, Dokumentation und Build-Eingaben |
| `build/aoe-iv/bin/<Projekt>/` | .NET-Kompilate nach Konfiguration und Zielframework |
| `build/aoe-iv/obj/<Projekt>/` | NuGet-/MSBuild-Zwischendateien |
| `build/aoe-iv/TestResults/` | TRX-Testprotokolle |
| `build/aoe-iv/AoE4-Cheat-Tasten/` | Eigenständige EXE als Eingang für das Setup |
| `build/aoe-iv/delivery/AoE4-Cheats-Setup.exe` | Fertiger Windows-Installer |

`Directory.Build.props` unter `project/aoe-iv/` gilt für alle vier .NET-Projekte und
verhindert vermischte Zwischenordner. Alte lokale `bin`-/`obj`-Ordner werden vom
SDK-Quellglob ausgeschlossen und beim neuen Build nicht weiterverwendet.
Die Lösung bleibt unter `project/aoe-iv/AoE4-Cheat-Tasten.slnx`.

Die veröffentlichte EXE enthält die .NET-Laufzeit.
EXE und Setup werden gegenwärtig ohne Authenticode-Signierung gebaut; es sind keine
privaten Schlüssel, Passwörter oder Maintainer-Secrets erforderlich. Ein lokaler
Release-Build benötigt weder Veröffentlichungsrechte noch die persönliche
Releases-Ablage des Maintainers. Das Setup übernimmt `BEDIENUNG.md` unter dem
bestehenden installierten Namen `README.md`.
Native Bibliotheken werden
beim ersten Start im benutzerspezifischen .NET-Bundle-Cache entpackt. Persönliche
JSON-Dateien oder Logs sind kein Bestandteil des Setups.

## Prüfungen und Grenzen

### Wiederholbare UI-Aufnahmen

```powershell
.\project\aoe-iv\Capture-Ui.ps1
```

Der Hilfsprozess unter `project/aoe-iv/tools/UiPreview/` verwendet die echten WinForms-
Ansichten und den Overlay-Renderer mit der Standardbelegung und synthetischem
Spielstatus. Er zeigt die Aufnahmefenster außerhalb des Desktops mit
`WS_EX_NOACTIVATE`, ändert den Vordergrund nicht und schreibt ausschließlich
unter `build/aoe-iv/`. Er startet weder Spielerkennung noch Tastaturhooks, liest keine
persönlichen Einstellungen und verändert keinen Windows-Autostart. Der Autostart-Test
verwendet ausschließlich einen zufällig benannten Schlüssel unter
`HKCU\Software\AoE4-Cheats-Tests` und entfernt diesen anschließend wieder.

162 Overlay-Layouts decken beide Gruppen, 96/144/192 DPI, 50/100/200 % Größe,
8/11/24 pt und drei verfügbare Bildschirmflächen ab. Ein separater synthetischer
Tray-Ablauf prüft den unsichtbaren Start, Spielstart/-stopp, die eigenen Minimieren-/
Schließen-Knöpfe und das Freigeben der Hintergrunddienste. Windows-Nachrichten prüfen
Ziehfläche, Größenänderungsränder und Maximiergrenzen der eigenen Titelleiste.
Die Prüfung verfolgt den Mausweg zusätzlich durch die untergeordneten Titelleisten-
Container bis zum Hauptfenster beziehungsweise Fensterknopf und wiederholt ihn nach
Aktivierungs- und Deaktivierungsnachrichten. Beide Formen von `WM_NCCALCSIZE`
müssen die vollständige Clientfläche erhalten. Diese Nachrichtenprüfungen ersetzen
keine manuelle Abnahme des Ziehens und des Fokuswechsels auf dem sichtbaren Desktop.
Eine zusätzliche Prüfung startet einen eigenen Prüfprozess auf einem separaten
Windows-Desktop, ohne ihn sichtbar zu schalten. Dort bestimmt `WindowFromPoint` den Fensterknopf; native
`WM_LBUTTONDOWN`-/`WM_LBUTTONUP`-Nachrichten prüfen X und Minimieren einschließlich
Maus-Capture, wiederholtem Öffnen aus dem Tray und dem Abbrechen modaler Dialoge.
Das umgeht die Lücke von `PerformClick`, das keinen gedrückten Mausknopf nachbildet.
Geprüft werden auch Maximieren/Wiederherstellen, Titelleisten-Doppelklick,
Aktivierungswechsel zwischen zwei Fenstern und alle acht Größenänderungsränder.
Die nativen Windows-Schleifen für Verschieben und Größenänderung werden auf diesem
Desktop mit synthetischen Mausnachrichten durchlaufen. Ein auf den eigenen Prüfthread
begrenzter Nachrichtenfilter setzt dabei auch `MSG.pt`, damit der Ablauf unabhängig
von der tatsächlichen Desktop-Mausposition bleibt. Die Größenänderung beginnt mit
genügend Abstand zu den Bildschirmrändern, auch auf kleinen CI-Desktops. Feste Dialoge bleiben bei
Titelleisten-Doppelklick normal groß und lassen sich weiterhin verschieben.
Beide Einstellungsseiten werden mit 100/150/200 % Layout- und Schriftvergrößerung
aufgenommen und auf abgeschnittene Inhalte geprüft; die Autostart-Auswahl muss beim
Seitenwechsel erhalten bleiben und sich wieder abschalten lassen. Die MainForm-Aufnahmen
zeigen die Standardgröße und ein kleines Fenster. Diese synthetische Vergrößerung
ersetzt keine Abnahme beim tatsächlichen Wechsel zwischen Monitoren mit unterschiedlicher DPI.

Alle Aufnahmen einschließlich Tastenkürzel-Dialog werden zunächst unter `build/aoe-iv/ui-capture-<ID>/` erzeugt.
Erst nach erfolgreicher Gesamtprüfung ersetzt das Skript die Bilder unter
`build/aoe-iv/ui-preview/`. Nach Sichtprüfung die README-Bilder übernehmen:

```powershell
Copy-Item .\build\aoe-iv\ui-preview\aoe4-cheats-hauptfenster.png .\project\aoe-iv\docs\screenshots\aoe4-cheats-hauptfenster.png -Force
Copy-Item .\build\aoe-iv\ui-preview\einstellungen.png .\project\aoe-iv\docs\screenshots\aoe4-cheats-einstellungen.png -Force
Copy-Item .\build\aoe-iv\ui-preview\aoe4-cheats-overlay.png .\project\aoe-iv\docs\screenshots\aoe4-cheats-overlay.png -Force
```

Die Aufnahmen verwenden synthetische Daten und keine laufende Spielpartie.
Der Aufnahmeweg ist im vollständigen Build enthalten; ein Fehler bricht ihn ab.

### Core und Zielsystem

Die xUnit-Tests verwenden den plattformunabhängigen Core und Test-Doubles für
Spielerkennung und Eingabe. Sie bedienen kein laufendes Spiel und verändern
keinen Autostart. Geprüft werden unter anderem Katalog, Hotkeys, Migration,
Einstellungen, Sicherung, Overlay-Zustand, Warteschlange, Fokusverlust und Abbruch.

Die GitHub-Prüfung baut und testet mit .NET 10 auf Windows, erstellt das Setup
und kontrolliert Version und Ausgabepfade. Zusätzlich führt sie
`node --test project/aoe-iv/tools/ArtifactCleanup/Tests.cjs` sowie
`project/aoe-iv/Test-Installer.ps1` aus. Der Installer-Test ist auf einen frischen,
gehosteten GitHub-Runner begrenzt und verweigert die Ausführung im Benutzerprofil.
Er prüft Erstinstallation, tatsächlichen Tray-Start, ausdrückliches Öffnen,
Windows-Mauseingaben an die installierten Knöpfe für Maximieren, Wiederherstellen,
Minimieren und X, Update, Autostart-Auswahl und Deinstallation mit synthetischen Daten.
Auf einem Versionstag wird genau das
geprüfte Setup als GitHub-Release veröffentlicht.

Core-Tests bestätigen weder die tatsächliche Chat-Annahme im Spiel noch alle
spielabhängigen Eingabepausen. Eine solche Abnahme erfordert eine echte Partie
mit aktivierten Cheats. Ungeprüfte Spiel-/UI-Abläufe nicht als bestanden ausgeben.

Für Beiträge die [Projektregeln](../../../AGENTS.md) beachten und relevante Tests
ausführen. Vorschläge über den vorhandenen GitHub-Issue-Tracker abstimmen.

- [Architektur](architektur.md)
- [Auslieferung](release.md)
- [Offizielle .NET-Dokumentation zur Ein-Datei-Veröffentlichung](https://learn.microsoft.com/en-us/dotnet/core/deploying/single-file/overview)
