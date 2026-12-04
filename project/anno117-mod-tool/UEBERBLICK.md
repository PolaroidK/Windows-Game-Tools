<p align="center"><img src="assets/app-icon.png" width="128" alt="Anno 117 Mod Studio – goldenes Aquädukt auf dunkelblauem Grund"></p>

# Anno 117 Mod Studio
[![Anno 117 Mod Studio prüfen](https://github.com/PolaroidK/Windows-Game-Tools/actions/workflows/anno117-mod-tool-check.yml/badge.svg)](https://github.com/PolaroidK/Windows-Game-Tools/actions/workflows/anno117-mod-tool-check.yml) ![Windows](https://img.shields.io/badge/Platform-Windows-0078D6?logo=windows&logoColor=white) ![C# / .NET 10](https://img.shields.io/badge/C%23%20%2F%20.NET%2010-512BD4?logo=dotnet&logoColor=white) 


Eine native C#-Windows-Anwendung zum Erstellen, Bearbeiten und Pflegen von Mods für **Anno 117: Pax Romana**. Sie richtet sich an Spieler, die eigene XML-Mods entwickeln oder vorhandene Mods als Projektkopie weiterbearbeiten möchten.


Dieser Bereich gehört zum Monorepository [Windows-Game-Tools](../../README.md). Der Produktstand ist Version **1.1**.
## Vorschau

![Echter WPF-Mod-Editor mit einem synthetischen Hafenprojekt und erzeugter ModOp](docs/screenshots/mod-editor.png)

Die [Vorschauanleitung](docs/VORSCHAU.md) beschreibt die wiederholbare Aufnahme ohne aktive Desktopübernahme und ohne persönliche Spiel- oder Moddaten.

## Funktionen

- Neue Mod-Projekte mit Anno-117-Modinfo, Beschreibungen und Spielstart-Eigenschaften erstellen.
- Beim Start die lokalen RDA-Spielarchive auf Änderungen prüfen und den GUID-Index automatisch aktualisieren.
- Assets über GUID, deutsche Spielnamen, interne Namen und Templates suchen; direkt definierte Eigenschaften und Original-XML anzeigen.
- Spielinhalte anhand ihrer Vorlagen, Komponenten und Basis-Assets einordnen; technische Ablaufknoten ausblenden und nach Spielbereich filtern.
- Per Doppelklick eigene Asset-Reiter öffnen. Verknüpfte Boni erscheinen beim zugehörigen Item oder Gebäude, getrennt nach Grundbonus, verstärktem Bonus und weiteren Wirkungen.
- Bonuswerte mit ihrer tatsächlichen Ziel-GUID ändern; Prozentwerte und gemeinsam verwendete Boni kennzeichnen.
- Geführt einen Wert ändern: Asset und Einstellung auswählen, Basiswert prüfen, neuen Wert eingeben oder verdoppeln/halbieren. Das Ergebnis wird als Mod-Patch gespeichert.
- Einfache XML-ModOps für `merge`, `replace`, `remove` und `add` mit Vorschau erzeugen.
- Neue Assets aus Vorlagen ableiten; freie GUIDs beim Speichern vergeben, belegte IDs überspringen und deutsche sowie englische Namen erzeugen. Privatbereich und eigene öffentliche Community-Blöcke werden getrennt behandelt.
- XML-, JSON-/JSONC-, Lua- und andere Textdateien bearbeiten; ungespeicherte Änderungen werden vor einem Wechsel abgefragt.
- Pflichtfelder und XML-Syntax prüfen, anschließend eine ZIP-Datei für die manuelle Installation erstellen.
- Mods im Spielordner installieren und aktualisieren. Eine vorhandene Version wird vorher separat gesichert.
- Installierte Mods einschließlich verschachtelter Sammlungen einlesen, Profilstatus anzeigen, sichern und als Quellprojekt kopieren.

Das eigene App-Icon wird in EXE, Fenster, Dialogen, Oberfläche und diesem Überblick verwendet. Es enthält Windows-Auflösungen von 16 bis 256 Pixeln.

## Voraussetzungen und Installation

**Windows x64**. Das Installationspaket enthält die .NET-Laufzeit; eine separate Runtime-Installation ist nicht erforderlich. Die Installation benötigt Administratorrechte und gilt für alle Benutzer. Für den Einsatz eigener Mods wird eine Installation von Anno 117 benötigt.

Das Windows-Installationspaket `Anno117ModStudio-<Version>.msi` aus dem [GitHub-Release](https://github.com/PolaroidK/Windows-Game-Tools/releases?q=anno117-mod-tool) herunterladen und öffnen. Der Zugriff auf das private Repository erfordert eine berechtigte Anmeldung. Das Paket ist unsigniert; das Release enthält auch eine Prüfsummendatei.

Das Programm liegt danach unter `%ProgramFiles%\Solvex\Anno 117 Mod Studio\Anno117ModStudio.exe` und hat einen Startmenüeintrag. Spätere Versionen ersetzen die vorhandene Installation; entfernt wird sie über **Installierte Apps**. Eine Installation mit dem früheren Setup (bis Version 1.0) wird beim Installieren still entfernt; Projekte und Einstellungen bleiben erhalten und werden beim ersten Start übernommen.

## Erste Schritte

1. Unter **Mod erstellen** Name, eine eindeutige ModID, Version und Beschreibung ausfüllen.
2. Das Projekt erstellen; es öffnet sich im Editor. Quellprojekte liegen standardmäßig unter `Dokumente/Anno 117 Mod Studio/Projects`.
3. **Geführt bearbeiten** wählen, das Asset suchen und per Doppelklick öffnen. Im neuen Reiter den Bonusbereich und die Einstellung auswählen.
4. Den neuen Wert eingeben und übernehmen. Die App schreibt einen XML-Patch in dein Mod-Projekt; die Spielarchive werden nur gelesen.
5. **Struktur prüfen** ausführen und Fehler beheben. Mit **ZIP erstellen** paketieren oder über **Im Spiel installieren** kopieren.
6. Die Aktivierung im Anno-Modprofil kontrollieren und das Verhalten im Spiel prüfen.

Unter **Installierte Mods** den Modordner wählen und **Einlesen** anklicken. **Als Projektkopie bearbeiten** legt eine getrennte Arbeitskopie an.

Für neue Inhalte **Projekt bearbeiten → Neues Asset** öffnen. Vorlage, deutschen Namen und **Privat verwenden** oder **Veröffentlichen** wählen. Erst **Asset als Mod speichern** vergibt die GUID. Öffentliche neue Inhalte benötigen einen eigenen reservierten Community-Block. Baumenü- und Händlerverknüpfungen werden anschließend ergänzt.

Die GUID-Suche verwendet die Daten deiner Installation einschließlich verfügbarer Patcharchive und Spielvorlagen. Deutsche Spieltexte haben Vorrang; technische Bezeichner ohne Spieltext werden über ein deutsches Glossar erklärt. Unbekannte Fach- und Eigennamen bleiben als Originalbezeichner erhalten. Vollständig geerbte Eigenschaftswerte und bereits angewandte Mods werden noch nicht simuliert.

Eine erfolgreiche Strukturprüfung bestätigt keine Update-Kompatibilität oder korrektes Verhalten im Spiel. Ein 3D-Editor ist nicht enthalten.

## Konfiguration und Daten

Projekte liegen standardmäßig unter `Dokumente/Anno 117 Mod Studio/Projects`; der Speicherort ist änderbar. Einstellungen und der lokale Spielindex liegen unter `%LOCALAPPDATA%/de.solvex.anno117modstudio`. Die Spielarchive werden lesend geöffnet; bestehende Mods werden als getrennte Projektkopie bearbeitet. Öffentliche GUID-Bereiche werden online geprüft, der Privatmodus benötigt dafür keine Verbindung. [Speicherorte und Bedienung](docs/BEDIENUNG.md) erklären die Einzelheiten.

## Entwicklung

Windows x64 und das in `global.json` festgelegte .NET-10-SDK verwenden. Nach einem berechtigten Klon vom Repository-Stamm:

```powershell
dotnet build project/anno117-mod-tool/Anno117ModStudio.slnx -c Release
dotnet run --project project/anno117-mod-tool/tests/Anno117ModStudio.Checks -c Release --no-build
dotnet run --project project/anno117-mod-tool/tests/Anno117ModStudio.UiChecks -c Release --no-build
dotnet build project/anno117-mod-tool/installer/Anno117ModStudio.Installer.wixproj -c Release --no-incremental -o build/anno117-mod-tool/delivery
```

Der lokale MSI-Build benötigt keine Maintainer-Dateien, privaten Schlüssel oder GitHub-Secrets. Die [Entwicklungsanleitung](docs/ENTWICKLUNG.md) beschreibt die isolierte Paketprüfung und den getrennten Veröffentlichungsweg.

## Hilfe und Mitwirken

- [Bedienung und Speicherorte](docs/BEDIENUNG.md)
- [Entwicklung, Build und Projektaufbau](docs/ENTWICKLUNG.md)
- [GUID-Bereiche und Reservierung](docs/GUID-BEREICHE.md)
- [Abgleich mit Modding-Werkzeugen und nächste Funktionen](docs/MODDING-WERKZEUG-ABGLEICH.md)
- [Änderungen](CHANGELOG.md)
- Fehler und Änderungsvorschläge mit Version und einem synthetischen Beispiel an die Projektverantwortlichen richten.
- [Anno-Modloader-Dokumentation](https://jakobharder.github.io/anno-mod-loader/)
- [Anno Modding Tools für VS Code](https://anno-mods.github.io/vscode-anno/)

## Lizenz und Verantwortliche

Repositoryinhaber: [PolaroidK](https://github.com/PolaroidK). Eine Lizenz für die Weiterverwendung des Gesamtprojekts ist noch nicht festgelegt. Für das aus RDAExplorer abgeleitete Archiv-Leseverfahren gelten die [Drittanbieterhinweise](THIRD_PARTY_NOTICES.md).

Dies ist ein unabhängiges Werkzeug. Anno und die zugehörigen Spielinhalte gehören ihren jeweiligen Rechteinhabern.
