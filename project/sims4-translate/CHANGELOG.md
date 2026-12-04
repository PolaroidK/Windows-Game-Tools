# Änderungen

## Noch nicht veröffentlicht

- `tools/Test-Application.ps1` und die Konsolen-Prüfprogramme unter `tests/` durch die xUnit-Projekte `tests/Sims4Translate.Tests` (mit Abnahme-Test des MSI und der verpackten Anwendung) und `tests/Sims4Translate.UiTests` mit den Teststufen des Bausteins dotnet-tests und `testplan.json` ersetzt; `tests/WorkingFiles.cs` entfällt. Die Vorschau entsteht über `SIMS4_TRANSLATE_VORSCHAU`.

## Version 1.1 – 4. Dezember 2026

- Installation als Windows-Installationspaket `Sims4-Translate-1.1.msi` (WiX) statt Inno-Setup. Hersteller ist Solvex; das Programm liegt fest unter `%ProgramFiles%\Solvex\Sims4-Translate` mit Startmenüeintrag für alle Benutzer, auf Wunsch mit Desktop-Verknüpfung (`DESKTOPSHORTCUT=1`). Updates ersetzen die vorhandene Installation, die Deinstallation läuft über „Installierte Apps“.
- Eine Installation mit dem früheren Setup im Benutzerprofil wird beim Installieren still mit dessen Deinstallationsprogramm entfernt. Wörterbücher und Einstellungen bleiben erhalten.
- Technische Kennung `de.solvex.sims4translate`. Beim ersten Start wird das Profil `%LOCALAPPDATA%\Sims4Uebersetzer` vollständig nach `%LOCALAPPDATA%\de.solvex.sims4translate` verschoben.
- Ein Prüfskript `tools/Test-Application.ps1` ersetzt `Build.ps1`, `tools/build.ps1`, `tools/check-structure.ps1`, `tools/test-installer.ps1` und `tools/WorkingFiles.ps1`; die Installationsprüfung übernimmt die Installer-Abnahme des Bausteins windows-release, die Regel- und Verweisprüfung die Stammprüfung.
- Release-Weg auf die gemeinsamen Bausteine release-stand und windows-release umgestellt; `tools/Publish-LocalRelease.ps1` und `tools/Test-ReleasePublication.ps1` entfallen. Die Releases-Ablage füllt Brieftaube aus dem veröffentlichten GitHub-Release.

## Version 1.0 – 1. Dezember 2026

- Windows-Anwendung zum Übersetzen und Prüfen deutscher Sims-4-Modtexte.
- Package-/STBL-Bearbeitung mit deutschen Arbeitskopien, Originalzuordnung und Erhalt anderer Modressourcen.
- DCT-/CSV-Wörterbücher, normalisiertes Zusammenführen und Lernen ohne doppelte Ausgangsbegriffe.
- Durchsuchbares Wörterbuch mit Wörtern und festen Begriffen; Wörterbuchhilfe für selbst zu überarbeitende Beschreibungen.
- Getrennter Modtext-Speicher mit inhaltlich geprüften vollständigen Übersetzungsbausteinen.
- Bearbeiten, Suchen, Filtern, Ersetzen, Validieren, Rückgängig und Fortsetzen unfertiger Arbeit.
- Offline-Sprachregeln sowie optionale Google-Übersetzung und Groq-Übersetzung/Lektorat mit geschützten Platzhaltern.
- Mod-Prüfung, Sortierpläne und gesicherte Resource.cfg-Prioritäten.
- Eigenes Logo, gemeinsames Designsystem einschließlich Fensterleisten und Datei-/Ordnerauswahl sowie feste Windows-Installation.
