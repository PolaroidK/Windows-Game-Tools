# Entwicklung und Projektaufbau

## Voraussetzungen

Die Anwendung verwendet C#, WPF und .NET 10. Für den Build ist unter Windows x64 das in `global.json` deklarierte SDK 10.0.403 oder ein kompatibles Patch derselben Featureband erforderlich, für Skripte PowerShell 7. Die selbstenthaltene Runtime ist auf 10.0.14 festgelegt. Die Anwendung verwendet keine zusätzlichen NuGet-Bibliotheken; das MSI entsteht mit dem WiX-Toolset (`WixToolset.Sdk` und `WixToolset.Util.wixext` 6.0.2), das über NuGet bezogen wird. Ein separat installierter Installer-Compiler wird nicht benötigt.

## Einrichtung

Ein berechtigter frischer Klon enthält alle eigenen Quellen, Werkzeuge, Ressourcen und synthetischen Fixtures. Keine Dateien aus `build/anno117-mod-tool/`, persönliche Profile, Spielarchive oder private Maintainer-Dateien übernehmen. Das SDK, die offiziellen .NET-Runtimepacks und das WiX-SDK werden über die deklarierten .NET-/NuGet-Wege bezogen. Ein eigener lokaler Build braucht keine GitHub-Anmeldung oder privaten Signierschlüssel. Die Ausgabe ist unsigniert.

## Aufbau

```text
project/anno117-mod-tool/                  Quellcode und Build-Eingaben
  Anno117ModStudio.slnx                    Projektmappe
  Directory.Build.props                    Versionsstelle, Hersteller, Produktdaten und Ausgabeorte
  src/Anno117ModStudio/                    WPF-Oberfläche
  src/Anno117ModStudio.Core/               Dateiformate, ModOps, Prüfung, Export, Modinstallation
  installer/                               WiX-Projekt des MSI (Package.wxs, Anno117ModStudio.Installer.wixproj)
  tests/Anno117ModStudio.Tests/            xUnit-Tests der Kernfunktionen
  tests/Anno117ModStudio.UiTests/          xUnit-Tests der WPF-Oberfläche (Layout, Reiter, Datenordner, Vorschau)
  testplan.json                            Funktionseinheiten der Teststufe 3
  tools/IconBuilder/                       PNG nach ICO mit mehreren Auflösungen
  tools/GameDataInspector/                 Diagnose echter Spieldaten (--scan-guids, --index-game, --inspect-rda)
  assets/                                  App-Icon als PNG und ICO
  licenses/                                Unveränderte Lizenztexte der mitgelieferten .NET-Laufzeit
  docs/                                    Ausführliche Dokumentation
build/anno117-mod-tool/                    Temporäre Build-Ausgaben (nicht versioniert)
build/anno117-mod-tool/delivery/           MSI
```

`Directory.Build.props` legt `bin` und `obj` für jedes Teilprojekt einschließlich des WiX-Projekts unter dem gemeinsamen `build/anno117-mod-tool/` ab. Fertige Binärdateien werden über GitHub-Releases verteilt, statt sie in der Git-Historie zu speichern.

Die technische Kennung ist `de.solvex.anno117modstudio`. Sie benennt den Datenordner `%LOCALAPPDATA%\de.solvex.anno117modstudio` (Einstellungen und Spieldaten-Cache) und die prozessübergreifende GUID-Sperre `Local\de.solvex.anno117modstudio.guidallocation`. `AppPaths.TakeOverPreviousDataDirectory` verschiebt beim ersten Start den bis Version 1.0 genutzten Ordner `%LOCALAPPDATA%\Anno117ModStudio` vollständig an den neuen Ort, solange dort noch nichts liegt; schlägt das fehl, beendet sich die App mit einem Hinweis, statt die bisherigen Einstellungen mit einem leeren Ordner zu verdecken. Projekte unter `Dokumente/Anno 117 Mod Studio` bleiben, wo sie sind.

Gewöhnliche entbehrliche Arbeitsdateien der Anwendung werden wiederherstellbar in den Windows-Papierkorb verschoben; Testausgaben löschen die Tests direkt. Vorhandene Mod-Originalsicherungen und offene Nutzerarbeit sind keine pauschalen Aufräumziele.

## Bauen

Alle folgenden Befehle werden im Repository-Stamm ausgeführt:

```text
dotnet build project/anno117-mod-tool/Anno117ModStudio.slnx -c Release
dotnet run --project project/anno117-mod-tool/src/Anno117ModStudio
```

Windows-Installationspaket mit App und .NET-Laufzeit:

```text
dotnet build project/anno117-mod-tool/installer/Anno117ModStudio.Installer.wixproj -c Release --no-incremental -o build/anno117-mod-tool/delivery
```

Das WiX-Projekt veröffentlicht die Anwendung selbst als eigenständige Ein-Datei-EXE für win-x64 und verpackt sie mit `THIRD_PARTY_NOTICES.md` und den Lizenztexten (Ordner `Lizenzen`) in `Anno117ModStudio-<Version>.msi`. `--no-incremental` ist nötig, weil geänderte Anwendungsquellen keine Eingabe des WiX-Projekts sind. `-p:Version=<Version>` setzt nur die Paketversion. Das MSI (Hersteller Solvex, `UpgradeCode` 57402E9C-90E6-46E6-869F-9C94E305573E) installiert für alle Benutzer nach `%ProgramFiles%\Solvex\Anno 117 Mod Studio`, legt einen Startmenüeintrag an und ersetzt bei Updates die vorhandene Installation. Es entfernt eine Installation des früheren Setups des installierenden Kontos still: Ordner `%LOCALAPPDATA%\Programs\Anno 117 Mod Studio`, Startmenüverknüpfung und den Eintrag `Anno117ModStudio` unter „Installierte Apps“. Die Prüfsummendatei `SHA256SUMS-<Version>.txt` erzeugt der Release-Weg.

Icon nach Änderung der Quelldatei neu erzeugen:

```text
dotnet run --project project/anno117-mod-tool/tools/IconBuilder -- project/anno117-mod-tool/assets/app-icon.png project/anno117-mod-tool/assets/app-icon.ico
```

Die ICO-Datei enthält PNG-Frames mit 16, 24, 32, 48, 64, 128 und 256 Pixeln. PNG und ICO werden aus derselben Quelldatei eingebunden. `app-icon.png` wurde am 5. November 2026 mit einem Bildgenerator erzeugt; das Motiv ist eine unabhängige Aquädukt- und Werkzeugsymbolik, kein offizielles Anno-Logo. Verwendeter Prompt:

```text
Use case: logo-brand. Asset type: premium Windows desktop app icon for an independent Anno 117 mod creation studio. Design one refined iconic emblem: a sculptural Roman aqueduct arch integrated with a subtle precision-tool / hexagonal modular outline, conveying Roman architecture and creative software. A bold simple silhouette readable at 24 pixels; large central arch, two sturdy pillars, restrained symmetrical geometry. Deep midnight navy rounded-square tile, rich brushed champagne gold emblem, very subtle teal accent and dimensional beveled edges, premium restrained lighting, crisp clean edges. Square centered composition with generous safe margin. No letters, numerals, words, watermark, official game logo, tiny intricate leaves, mockup or background scene. Icon artwork only, full square canvas, high quality.
```

## Prüfen

```text
pwsh project/tools/dotnet-tests/Test-Stufen.ps1 -Bereich anno117-mod-tool -Stufe 1
pwsh project/tools/dotnet-tests/Test-Stufen.ps1 -Bereich anno117-mod-tool -Stufe 2
pwsh project/tools/dotnet-tests/Test-Stufen.ps1 -Bereich anno117-mod-tool -Stufe 3 -Alle
pwsh project/tools/dotnet-tests/Test-Stufen.ps1 -Bereich anno117-mod-tool -Stufe 4
```

Geprüft wird mit den xUnit-Projekten `tests/Anno117ModStudio.Tests` und `tests/Anno117ModStudio.UiTests` über den Baustein `dotnet-tests` ([gemeinsame Entwicklung](../../docs/ENTWICKLUNG.md)). Stufe 1 (`Grundlagen`) prüft Papierkorbbereinigung und Datenordner-Übernahme, Stufe 2 (`Grundtest`) das Anlegen eines Mod-Projekts und den Editor mit einer gespeicherten ModOp. Stufe 3 führt die Einheiten aus `testplan.json` aus: `mod-projekte`, `spieldaten`, `guid-vergabe` und `oberflaeche`; ohne `-Alle` nur die seit `TEST_BASIS` beziehungsweise `origin/main` geänderten. Stufe 4 hat keine eigenen Abnahme-Tests und führt die Installer-Abnahme aus. Die Kerntests verwenden selbst erzeugte temporäre Mods unter `build/anno117-mod-tool/tests/`. Es deckt Metadaten/JSONC, XML-Maskierung, ungültige GUIDs und Pfade, Kommentare, ZIP-Struktur, Sicherung bei Aktualisierung sowie alte und neue Modprofile ab. Es verändert keine installierten Benutzermods und prüft kein Spielverhalten.

Die Kernprüfungen umfassen außerdem die GUID-Vergabe: Community-Blöcke und Moddernamen, deaktivierte Mods, Include-Dateien, Bereichsselektoren, Belegung durch Text-IDs, unverändernde Vorschauen, erneute Kollisionsprüfung beim Speichern, parallele Instanzen sowie die Wiederherstellung der Projektdateien nach einem Schreibfehler. Der Assistent erzeugt deutsche und englische Texte mit derselben `LineId` wie die Asset-GUID.

Die WPF-Tests laden die echten Oberflächen und Kontrollvorlagen mit synthetischen Assetdaten. Sie prüfen Formulargrenzen, gleiche Feldhöhen, Checkbox- und Textausrichtung, Inhaltsschriftfarbe, Öffnen per Doppelklick, Wiederverwenden und Schließen von Reitern, Suchzustand und Bonus-GUID-Übernahme bei 1060×740, 1280×850 und 1600×1000. Sie kontrollieren zusätzlich fehlendes horizontales Scrollen in den Einstellungen, deutsche Aktionsbeschriftungen, den Editor nach erneutem Laden, gesperrtes Speichern unvollständiger neuer Assets und die einmalige Übernahme des bisherigen Datenordners an synthetischen Ordnern. Diese Größenprüfungen sind kein Nachweis für jede mögliche Windows-DPI- oder Monitorkonfiguration.

Alle Pfade der WPF-Tests liegen in einem eigenen temporären `Anno117ModStudio-…`-Bereich, den der Testlauf am Ende löscht. `ANNO117_MOD_STUDIO_TEST_ROOT` ist ausschließlich dafür vorgesehen; ungültige, nicht temporäre oder verknüpfte Ziele werden abgelehnt. Mit gesetztem Prüfpfad übernimmt die App keinen Datenordner. WPF-Tests laden keine persönlichen Einstellungen und keine echten Spielarchive.

Die Installer-Abnahme des Bausteins windows-release (Stufe 4) baut das MSI in einer älteren und der aktuellen Version und prüft auf einem GitHub-Runner Installation, Update mit genau einem Eintrag unter „Installierte Apps“ und Deinstallation. Lokal baut sie nur und bricht danach bewusst ab.

### Abnahme

- [ ] Installation des MSI bei vorhandener Installation des früheren Setups: genau ein Eintrag „Anno 117 Mod Studio“ unter „Installierte Apps“, Programm unter `%ProgramFiles%\Solvex\Anno 117 Mod Studio`, alter Ordner und alte Verknüpfung entfernt.
- [ ] Erster Start: Fenstertitel zeigt die neue Version; Einstellungen und Spieldaten-Cache liegen unter `%LOCALAPPDATA%\de.solvex.anno117modstudio`, der alte Ordner ist verschwunden.
- [ ] Vorhandene Projekte unter `Dokumente/Anno 117 Mod Studio/Projects` öffnen sich unverändert.
- [ ] GUID-Suche liest die echte Spielinstallation; ein neues Asset lässt sich speichern.
- [ ] Update auf eine spätere Version erhält Einstellungen und Projekte.
- [ ] Deinstallation entfernt Programm und Startmenüeintrag; Einstellungen und Projekte bleiben erhalten.

## Vorschau

Das Aufnahmeverfahren für `docs/screenshots/mod-editor.png` steht in [VORSCHAU.md](VORSCHAU.md).

## Version und Release

Die Versionsstelle ist `<Version>` in `project/anno117-mod-tool/Directory.Build.props`. Fenstertitel, Produktversion, Release-Tag und Auslieferungsnamen verwenden `X.X`. Nur die internen Windows-Felder `AssemblyVersion` und `FileVersion` verwenden `X.X.0.0`. Die Produktversion enthält keinen Commit-Hash. Der Bereichstag lautet `anno117-mod-tool/v<Version>`; der Text des aktuellen Releases steht in [RELEASE_NOTES.md](RELEASE_NOTES.md), ältere Fassungen in [CHANGELOG.md](../CHANGELOG.md).

Ein Tag-Push veröffentlicht nichts. Der Release-Weg `anno117-mod-tool-release.yml` wird manuell auf dem bestehenden Bereichstag gestartet (Eingabe `tag` mit demselben Wert). Er prüft Tag, Versionsstelle und erste Zeile der Release-Notes mit `project/tools/release_state.py`, führt parallel den Prüfweg `anno117-mod-tool-check.yml` aus, führt Stufe 4 aus, baut dabei das MSI mit der Installer-Abnahme, prüft Installation, Update und Deinstallation und erzeugt die Prüfsummendatei. Nur mit `publish=true` und wenn alle Jobs grün sind, legt er den GitHub-Release „Anno 117 Mod Studio <Version>“ mit `docs/RELEASE_NOTES.md`, `Anno117ModStudio-<Version>.msi` und `SHA256SUMS-<Version>.txt` an; vorhandene Releases werden nicht überschrieben.

Die Releases-Ablage unter `<Dokumente>/Releases` füllt ausschließlich Brieftaube aus dem veröffentlichten GitHub-Release; Werkzeuge und Workflows dieses Repositorys legen dort nichts ab, lokale Builds bleiben unter `build/`.

## CI

`anno117-mod-tool-check.yml` läuft bei jedem Push und Pull Request mit Änderungen unter `project/anno117-mod-tool/` oder an der Installer-Abnahme auf einem Windows-Runner. Er ruft den gemeinsamen Prüfablauf `repository-dotnet-check.yml` auf, der die Stufen 1 bis 3 ausführt; Stufe 3 wählt die Einheiten nach der Änderung gegen den vorherigen Stand. Die Installer-Abnahme mit Installation, Update und Deinstallation läuft als Stufe 4 im Release-Weg. Regeldatei und Verweise prüft die Stammprüfung in `repository-check.yml`. Der Prüfweg lädt keine Dateien hoch und verändert weder Releases noch Repository-Einstellungen.
