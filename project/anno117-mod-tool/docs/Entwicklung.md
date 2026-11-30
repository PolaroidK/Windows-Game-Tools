# Entwicklung und Projektaufbau

Die Anwendung verwendet C#, WPF und .NET 10. Für den Build ist unter Windows x64 das in `global.json` deklarierte SDK 10.0.403 oder ein kompatibles Patch derselben Featureband erforderlich. Die selbstenthaltene Runtime ist auf 10.0.14 festgelegt. Die Projekte verwenden keine zusätzlichen NuGet-Bibliotheken. Der Installer installiert die .NET-Laufzeit zusammen mit der App in das Benutzerprofil.

Die sichtbare App-Version bleibt `1.0`, bis der Nutzer ausdrücklich eine Erhöhung beauftragt. Fenstertitel, Produktversion, Release-Tag und Auslieferungsnamen verwenden `X.X`. Nur die internen Windows-Felder `AssemblyVersion` und `FileVersion` verwenden `1.0.0.0`. Die Produktversion enthält keinen Commit-Hash.

```text
README.md                 Einstieg
project/anno117-mod-tool/                  Quellcode und Build-Eingaben
  Anno117ModStudio.sln     Visual-Studio-Projektmappe
  Anno117ModStudio/        WPF-Oberfläche
  Anno117ModStudio.Core/   Dateiformate, ModOps, Prüfung, Export, Installation
  Anno117ModStudio.Checks/ Prüfprogramm für Kernfunktionen
  Anno117ModStudio.UiChecks/ Layout- und Reiterprüfungen mit WPF
  tools/IconBuilder/      PNG nach ICO mit mehreren Auflösungen
  assets/                 Gemeinsames App-Icon und Generierungsangaben
  docs/                   Ausführliche Dokumentation
build/anno117-mod-tool/                    Temporäre Build-Ausgaben (nicht versioniert)
build/anno117-mod-tool/delivery/                     Setup-EXE und Auslieferungsdateien
```

`Directory.Build.props` legt `bin` und `obj` für jedes Teilprojekt unter dem gemeinsamen `build/anno117-mod-tool/` ab. `.gitignore`, `.editorconfig` und `.gitattributes` bleiben als Repository-Konfiguration im Stamm. Fertige Binärdateien werden über GitHub-Releases verteilt, statt sie in der Git-Historie zu speichern.

Alle folgenden Befehle werden im Projektstamm ausgeführt:

```text
pwsh -File project/anno117-mod-tool/tools/Test-Repository.ps1
dotnet build project/anno117-mod-tool/Anno117ModStudio.sln -c Release
dotnet run --project project/anno117-mod-tool/Anno117ModStudio.Checks -c Release

dotnet run --project project/anno117-mod-tool/Anno117ModStudio.UiChecks -c Release
dotnet run --project project/anno117-mod-tool/Anno117ModStudio
```

Der vorbereitete GitHub-Actions-Workflow soll dieselben Build- und Prüfprogramme auf einem Windows-Runner bei Pushes auf `main`, bei Versions-Tags `anno117-mod-tool/v*` und bei Pull Requests gegen `main` ausführen. Der Workflow wurde im neuen Monorepository noch nicht auf GitHub geprüft. Zusätzlich werden das Windows-Setup samt Prüfsummendatei gebaut und Erstinstallation, Start, Aktualisierung, vier Fehler-/Rücksicherungsfälle und Deinstallation isoliert geprüft. Der Workflow lädt keine Dateien hoch und verändert weder Releases noch Repository-Einstellungen.

Windows-Setup mit App und .NET-Laufzeit:

```text
pwsh -File project/anno117-mod-tool/tools/Build-WindowsInstaller.ps1
```

Das Skript erstellt `build/anno117-mod-tool/delivery/Anno117ModStudio-1.0-win-x64-Setup.exe` und `build/anno117-mod-tool/delivery/SHA256SUMS-1.0.txt`. Die Setup-Datei ist das vollständige C#-WPF-Programm: Außerhalb des Installationsordners zeigt es das Installationsfenster; nach der Installation startet dieselbe EXE die App. Installations- und Deinstallationsfenster verwenden dieselben zentralen Designressourcen wie die ModStudio-Fenster. Die App installiert sich unter `%LOCALAPPDATA%\Programs\Anno 117 Mod Studio`, legt einen Startmenüeintrag und einen Deinstallationseintrag in den Windows-Einstellungen an.

## Lokale Release-Ablage

Ein lokaler Build erstellt das Setup und die vereinbarte Prüfsummendatei unter `build/anno117-mod-tool/delivery/`. Eine Veröffentlichung erfolgt ausschließlich auf entsprechenden Auftrag. Das Produkt verwendet den Tag `anno117-mod-tool/v<Produktversion>`.

Nach einer gesondert beauftragten Veröffentlichung kann der berechtigte Eigentümer die veröffentlichten Dateien bytegeprüft in den Windows-Dokumente-Ordner unter `Releases/Windows/Anno117-Mod-Tool` übernehmen:

```powershell
pwsh -File project/anno117-mod-tool/tools/Publish-LocalRelease.ps1 -Tag anno117-mod-tool/v1.0
```

Das Skript prüft den sauberen Quellstand, den unveränderten Produktbereich, Tag und GitHub-Commit. Die heruntergeladenen Dateien werden gegen ihre GitHub-SHA-256-Digests geprüft; die Prüfsumme muss auch zum Setup passen. Ein separater lokaler Neubau ist dafür nicht erforderlich. Mit `-Repository` und `-DestinationDirectory` können eigene Ziele angegeben werden. Der normale lokale Build braucht keinen GitHub-Zugang und verändert die persönliche Releases-Ablage nicht.

Das Prüfprogramm verwendet selbst erzeugte temporäre Mods. Es deckt Metadaten/JSONC, XML-Maskierung, ungültige GUIDs und Pfade, Kommentare, ZIP-Struktur, Sicherung bei Aktualisierung, Selbstinstallation sowie alte und neue Modprofile ab. Es verändert keine installierten Benutzermods und prüft kein Spielverhalten.

Die WPF-Prüfungen laden die echten Oberflächen und Kontrollvorlagen mit synthetischen Assetdaten. Sie prüfen Formulargrenzen, gleiche Feldhöhen, Checkbox- und Textausrichtung, Inhaltsschriftfarbe, Öffnen per Doppelklick, Wiederverwenden und Schließen von Reitern, Suchzustand und Bonus-GUID-Übernahme bei 1060×740, 1280×850 und 1600×1000. Zusätzlich wird die laufende App visuell geprüft. Diese Größenprüfungen sind kein Nachweis für jede mögliche Windows-DPI- oder Monitorkonfiguration.

Die Kernprüfungen umfassen außerdem die GUID-Vergabe: Community-Blöcke und Moddernamen, deaktivierte Mods, Include-Dateien, Bereichsselektoren, Belegung durch Text-IDs, unverändernde Vorschauen, erneute Kollisionsprüfung beim Speichern, parallele Instanzen sowie die Wiederherstellung der Projektdateien nach einem Schreibfehler. Der Assistent erzeugt deutsche und englische Texte mit derselben `LineId` wie die Asset-GUID. Die WPF-Prüfungen kontrollieren zusätzlich fehlendes horizontales Scrollen in den Einstellungen, deutsche Aktionsbeschriftungen, den Editor nach erneutem Laden und gesperrtes Speichern unvollständiger neuer Assets.

Icon nach Änderung der Quelldatei neu erzeugen:

```text
dotnet run --project project/anno117-mod-tool/tools/IconBuilder -- project/anno117-mod-tool/assets/app-icon.png project/anno117-mod-tool/assets/app-icon.ico
```

Die ICO-Datei enthält PNG-Frames mit 16, 24, 32, 48, 64, 128 und 256 Pixeln. PNG und ICO werden aus derselben Quelldatei eingebunden. Angaben zur Entstehung stehen in [ICON_PROMPT.md](../assets/ICON_PROMPT.md).


## Frischer Arbeitsstand und Paketprüfung

Ein berechtigter frischer Klon enthält alle eigenen Quellen, Werkzeuge, Ressourcen und synthetischen Fixtures. Keine Dateien aus `build/anno117-mod-tool/`, persönliche Profile, Spielarchive oder private Maintainer-Dateien übernehmen. Das SDK und die offiziellen .NET-Runtimepacks werden über die deklarierten .NET-/NuGet-Wege benötigt; zusätzliche Drittanbieter-NuGet-Bibliotheken werden nicht verwendet. Ein eigener lokaler Build braucht keine GitHub-Anmeldung oder privaten Signierschlüssel. Die Ausgabe ist unsigniert.

```powershell
pwsh -File project/anno117-mod-tool/tools/Build-WindowsInstaller.ps1
pwsh -File project/anno117-mod-tool/tools/Test-WindowsInstaller.ps1
```

`-OutputDirectory` am Buildskript wählt bei Bedarf einen eigenen Ausgabeordner unter `build/anno117-mod-tool/`; der Standard ist `build/anno117-mod-tool/delivery/`. `-SetupPath` richtet den Installationstest auf genau diese Ausgabe. Der Test startet die tatsächlich gebaute Single-File-EXE, prüft deren Windows-Version, Verknüpfung, Registrierungsdaten und mitgelieferte Lizenztexte. Anschließend werden vier Installationsfehler nach Kopie, Ordnerwechsel, Verknüpfung und Registrierung provoziert und die Wiederherstellung des vorherigen Stands geprüft. Eine erfolgreiche Aktualisierung entfernt nur die vorherigen Programmdateien. Deinstallation und Updates erhalten die isolierten Nutzerdaten.

Alle Pfade und der Test-Deinstallationseintrag liegen in einem eigenen temporären `Anno117ModStudio-…`-Bereich. `ANNO117_MOD_STUDIO_TEST_ROOT` ist ausschließlich dafür vorgesehen; ungültige, nicht temporäre oder verknüpfte Ziele werden abgelehnt. Die internen `--test-*`-Aufrufe sind nur mit diesem isolierten Bereich nutzbar. WPF-Prüfungen laden keine persönlichen Einstellungen und keine echten Spielarchive. Vorhandene produktive Installationen, Projekte und Modordner werden dadurch weder geprüft noch verändert. Eine reguläre interaktive Installation außerhalb der Testumgebung benötigt weiterhin die bewusste Nutzeraktion.

Die WPF-Prüfung umfasst aktuell 13 Fälle, die Kernprüfung 62 Fälle. Reine Größenprüfungen ersetzen keine vollständige Geräte-/DPI-Abnahme; das konkrete neue Aufnahmeverfahren steht unter [Vorschau.md](Vorschau.md). Die nativen Installationstests starten ein unsichtbares Fenster mit echten Kontrollvorlagen und synthetischen Pfaden. Eine Ingame-Abnahme ist damit nicht erfolgt.

## Aktueller Vorbereitungsauftrag und Bereinigung

Version 1.0 ist lokal vorbereitet und das Monorepository besitzt einen ersten lokalen Commit. Tags, Releases und GitHub-Einstellungen wurden damit nicht veröffentlicht. Erst dann werden Installer und Prüfsummendatei mit dem tatsächlichen Release und der persönlichen Releases-Ablage verglichen.

Gewöhnliche entbehrliche Arbeitsdateien werden wiederherstellbar in den Windows-Papierkorb verschoben. Nur eigene temporäre Dateien eines GitHub-gehosteten Runners dürfen direkt entfernt werden. Vorhandene Mod-Originalsicherungen und offene Nutzerarbeit sind keine pauschalen Aufräumziele. Die eigenen Installationsstufen werden transaktional ersetzt; verknüpfte Installationsziele werden abgelehnt. Nach einem Fehler werden Programmstand, Verknüpfung und Windows-Eintrag zurückgestellt. Gelingt nach einem erfolgreichen Update die Bereinigung des vorherigen Programmstands nicht, bleibt er erhalten und die Oberfläche nennt den Rückstand.
