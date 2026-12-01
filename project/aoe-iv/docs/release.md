# Build und Auslieferung

AoE4-Cheats wird unabhängig von den anderen Produkten dieses Repositories versioniert. Die aktuelle Produktversion steht in `project/aoe-iv/AoE4-Cheat-Tasten/AoE4-Cheat-Tasten.csproj`; der zugehörige Tag lautet `aoe-iv/v<Produktversion>`.

## Lokaler Build

Windows x64, .NET 10 und Inno Setup 6.3 oder neuer werden benötigt. Aus dem Repository-Stamm:

```powershell
pwsh -NoProfile -File project/aoe-iv/Build.ps1
```

Das Skript baut die Anwendung, führt die Core- und isolierten Oberflächenprüfungen aus und erzeugt `build/aoe-iv/delivery/AoE4-Cheats-Setup.exe`. Die Ausgabe ist ein lokaler Prüfbuild; sie installiert und veröffentlicht nichts und verändert keine fertige Releases-Ablage.

Der Installer-Lebenszyklustest `project/aoe-iv/Test-Installer.ps1` ist ausschließlich auf einem frischen gehosteten GitHub-Runner vorgesehen. Er prüft Installation, Tray-Start, Aktualisierung und Deinstallation in der isolierten Umgebung. Eine echte Spielpartie und die Annahme von Texteingaben durch das Spiel bleiben eine gesonderte Abnahme.

## Veröffentlichung und lokale Ablage

Ein Commit, Push oder GitHub-Release erfolgt nur im entsprechenden Auftrag. Ein Release verwendet denselben überprüften Versionscommit und das bereichsbezogene Tag. Das [Release 1.0](https://github.com/PolaroidK/Windows-Game-Tools/releases/tag/aoe-iv/v1.0) ist veröffentlicht; weitere Veröffentlichungen benötigen einen entsprechenden Auftrag.

Bei einer beauftragten fertigen Auslieferung liegt die bytegeprüfte Setup-Datei unter `<Dokumente>/Releases/Windows/AoE4-Cheats/`. Vorhandene persönliche Einstellungen unter `%LOCALAPPDATA%/AoE4-Cheats` und fremde Dateien bleiben erhalten. Der lokale Build benötigt keine Signierschlüssel oder GitHub-Secrets.

Nach Veröffentlichung kann das geprüfte Release aus dem Repository-Stamm abgelegt werden:

```powershell
pwsh -File project/aoe-iv/tools/Publish-LocalRelease.ps1
```

Der saubere Arbeitsstand, der lokale und der GitHub-Bereichstag sowie der unveränderte Produktbereich werden geprüft. Das Setup wird heruntergeladen und mit dem GitHub-SHA-256-Digest verglichen; ein separater lokaler Neubau ist dafür nicht erforderlich. GitHub CLI mit Leserechten ist Voraussetzung.
