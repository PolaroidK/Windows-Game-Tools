# Änderungen

## Noch nicht veröffentlicht

- Prüfprogramme `tests/Anno117ModStudio.Checks` und `tests/Anno117ModStudio.UiChecks` in die xUnit-Projekte `tests/Anno117ModStudio.Tests` und `tests/Anno117ModStudio.UiTests` mit den Teststufen des Bausteins dotnet-tests und `testplan.json` überführt; die Diagnosemodi für echte Spieldaten liegen jetzt in `tools/GameDataInspector`. Die Vorschau entsteht über `ANNO117_MOD_STUDIO_VORSCHAU`.

## Version 1.1 – 4. Dezember 2026

- Installation als Windows-Installationspaket `Anno117ModStudio-1.1.msi` (WiX) mit Prüfsummendatei `SHA256SUMS-1.1.txt` statt des selbst installierenden Setups. Hersteller ist Solvex; das Programm liegt fest unter `%ProgramFiles%\Solvex\Anno 117 Mod Studio` mit Startmenüeintrag für alle Benutzer. Updates ersetzen die vorhandene Installation, die Deinstallation läuft über „Installierte Apps“.
- Eine Installation mit dem früheren Setup unter `%LOCALAPPDATA%\Programs\Anno 117 Mod Studio` wird beim Installieren still entfernt, samt Verknüpfung und Eintrag unter „Installierte Apps“. Projekte und Einstellungen bleiben erhalten.
- Technische Kennung `de.solvex.anno117modstudio` für Datenordner und GUID-Sperre. Beim ersten Start wird `%LOCALAPPDATA%\Anno117ModStudio` vollständig nach `%LOCALAPPDATA%\de.solvex.anno117modstudio` verschoben.
- Installations-, Deinstallations- und Selbstinstallationscode der Anwendung entfernt; `tools/Build-WindowsInstaller.ps1`, `tools/Test-WindowsInstaller.ps1`, `tools/Test-Repository.ps1` und `tools/WorkingFiles.ps1` entfallen zugunsten des WiX-Projekts, der Installer-Abnahme des Bausteins windows-release und der Stammprüfung.
- Neue Mods sind mit Ersteller „Solvex“ und der ModID „meine-mod-solvex“ vorbelegt; bestehende Mods bleiben unverändert.
- Datierte Prüfberichte entfernt; die Entstehung des App-Icons steht jetzt in `docs/ENTWICKLUNG.md`.
- Quellen nach `src/` und Prüfprogramme nach `tests/` verschoben; die Projektmappe ist jetzt `Anno117ModStudio.slnx`. Versionsstelle und Produktdaten stehen in `Directory.Build.props`, `THIRD_PARTY_NOTICES.md` und `licenses/` in der Bereichswurzel.
- Release-Weg auf die gemeinsamen Bausteine release-stand und windows-release umgestellt; `tools/Publish-LocalRelease.ps1` und `tools/Test-ReleasePublication.ps1` entfallen. Die Releases-Ablage füllt Brieftaube aus dem veröffentlichten GitHub-Release.

## Version 1.0 – 1. Dezember 2026

- Erste veröffentlichte Version: Windows-Setup `Anno117ModStudio-1.0-win-x64-Setup.exe` mit Prüfsummendatei `SHA256SUMS-1.0.txt`.
