<p align="center">
  <img src="src/AoE4-Cheat-Tasten/Assets/App.png" alt="AoE4-Cheats – IV-Tastenicon" width="180">
</p>

# AoE4-Cheats
[![AoE4-Cheats prüfen](https://github.com/PolaroidK/Windows-Game-Tools/actions/workflows/aoe-iv-check.yml/badge.svg)](https://github.com/PolaroidK/Windows-Game-Tools/actions/workflows/aoe-iv-check.yml) ![Windows](https://img.shields.io/badge/Platform-Windows-0078D6?logo=windows&logoColor=white) ![C# / .NET 10](https://img.shields.io/badge/C%23%20%2F%20.NET%2010-512BD4?logo=dotnet&logoColor=white) ![WinForms](https://img.shields.io/badge/UI-WinForms-512BD4?logo=windows&logoColor=white) 


AoE4-Cheats ist eine deutsche Windows-App für Spieler von **Age of Empires IV**,
die Cheats bequem per Tastenkürzel eingeben möchten. Sie öffnet den Spielchat,
tippt den gewählten Cheat Zeichen für Zeichen und sendet ihn mit Enter ab.
Eine einblendbare Übersicht zeigt die Belegung direkt über dem Spielfenster.


Dieser Bereich gehört zum Monorepository [Windows-Game-Tools](../../README.md). Der Produktstand ist Version **1.1**.
## Vorschau

Das Hauptfenster zeigt die 17 vorbelegten Cheats und ihre Tastenkürzel.

![AoE4-Cheats-Hauptfenster mit der unveränderten Beispielbelegung](docs/screenshots/aoe4-cheats-hauptfenster.png)

Die Vorschau zeigt die synthetische Standardbelegung; das Aufnahmeverfahren steht in [VORSCHAU.md](docs/VORSCHAU.md).

<details>
<summary>Einstellungen mit eigener Titelleiste ansehen</summary>

![Dunkle Einstellungen mit goldener Titelleiste und ausgeschaltetem Windows-Autostart](docs/screenshots/aoe4-cheats-einstellungen.png)

</details>

<details>
<summary>Überarbeitetes Spiel-Overlay ansehen</summary>

Die Standardbelegung direkt aus dem Overlay-Renderer mit synthetischen Daten:

![Overlay mit goldenen Tastenkappen und zehn Cheats der ersten Gruppe](docs/screenshots/aoe4-cheats-overlay.png)

</details>

## Funktionen

- 17 vorbelegte Cheats, darunter Rohstoffe, sofortiges Bauen und das Aufdecken der Karte.
- Eigene Tastenkombinationen mit Konfliktprüfung; Strg oder Alt als gemeinsamer Modifier.
- Klickdurchlässiges Overlay mit zwei Gruppen und anpassbarer Position, Größe und Schrift.
- Standardstart im Infobereich; Windows-Autostart standardmäßig aus und in den Einstellungen schaltbar.
- Dunkelblaue Fenster mit goldenen Fensterknöpfen; das Hauptfenster lässt sich verschieben, vergrößern, maximieren und wiederherstellen.
- Persönliche Belegungen und Einstellungen im Benutzerprofil; die Zwischenablage bleibt unangetastet.

## Voraussetzungen und Installation

Voraussetzungen sind **Windows x64** und Age of Empires IV. Im Spiel muss eine
Partie mit aktivierten Cheats laufen. Die .NET-Laufzeit ist im Programm enthalten;
für die Nutzung ist kein SDK erforderlich. Die Installation benötigt Administratorrechte.

Das Windows-Installationspaket `AoE4-Cheats-<Version>.msi` aus dem [GitHub-Release](https://github.com/PolaroidK/Windows-Game-Tools/releases?q=aoe-iv) herunterladen. Der Zugriff auf das private Repository erfordert eine berechtigte Anmeldung:

1. Das MSI ausführen und die Windows-Abfrage bestätigen. Es installiert nach `%ProgramFiles%\Solvex\AoE4-Cheats` und legt einen Startmenü-Eintrag an. Spätere Versionen ersetzen die vorhandene Installation; deinstalliert wird über **Einstellungen › Apps**.
2. Eine Installation mit dem früheren Setup (bis Version 1.0) wird dabei still entfernt. Persönliche Belegungen und Einstellungen bleiben erhalten und werden beim ersten Start übernommen, ebenso ein eingeschalteter Autostart.
3. Die App startet im Infobereich. Das Hauptfenster kann über das Tray-Icon oder Startmenü geöffnet werden. Der Windows-Autostart ist zunächst aus und kann in den Einstellungen aktiviert werden.

## Erste Schritte

1. In Age of Empires IV eine Partie mit aktivierten Cheats öffnen und den Spielchat schließen.
2. Das Spielfenster in den Vordergrund holen. **Strg + Numpad 1** sendet `smorgasbord`
   und fordert damit 100.000 von allen Rohstoffen an.
3. **Strg mindestens 250 ms halten**, um die erste Gruppe im Overlay zu sehen.
   Zusätzlich **Shift halten**, um zur zweiten Gruppe zu wechseln.
4. Für eigene Belegungen in der App auf ein Tastenkürzel klicken, eine neue
   Kombination erfassen und speichern. Die obere Zahlenreihe ist vom Ziffernblock getrennt.

Die Tastenkürzel sind nur aktiv, wenn ein unterstütztes AoE-IV-Spielfenster im
Vordergrund ist. Die App unterstützt die Prozessnamen der Steam- und
Microsoft-Store-/Xbox-Fassung. Schließen und Minimieren verbergen das Fenster im
Infobereich; über das Tray-Menü **Beenden** wird die App vollständig beendet.
Die Titelleiste verschiebt das Fenster; ein Doppelklick maximiert es oder stellt
die vorherige Größe wieder her. In Dialogen schließt **×** den Dialog ohne Speichern.

## Konfiguration und Daten

Vor dem ersten Start sind keine Konfigurationsdateien anzulegen. In den
Einstellungen lassen sich Eingabepausen, Autostart und Overlay ändern.
Eigene Daten liegen unter `%LOCALAPPDATA%\de.solvex.aoe4cheats`, getrennt von den Programmdateien.

Wenn das Overlay verdeckt wird, im Spiel **Randloses Fenster** verwenden.
Bei ausgelassenen Zeichen die Eingabepausen erhöhen. Läuft das Spiel mit
Administratorrechten, kann auch die App entsprechend erhöhte Rechte benötigen;
die Statusleiste weist auf diesen Konflikt hin.

- [Bedienungsanleitung mit vollständiger Cheat-Belegung, Datensicherung und Fehlerhilfe](docs/BEDIENUNG.md)
- Fehler und Änderungsvorschläge mit App-Version, Spielplattform und reproduzierbaren Schritten an die Projektverantwortlichen richten.

## Entwicklung

Für einen vollständigen Build werden Windows, das **.NET-10-SDK**, PowerShell 7
sowie Git benötigt. NuGet muss für Restore erreichbar sein; das WiX-Toolset kommt
als NuGet-SDK. Mit den deklarierten Werkzeugen:

```powershell
cd Windows-Game-Tools
pwsh project/tools/dotnet-tests/Test-Stufen.ps1 -Bereich aoe-iv -Stufe 3 -Alle
dotnet build project/aoe-iv/installer/AoE4Cheats.Installer.wixproj -c Release --no-incremental -o build/aoe-iv/delivery
```

Die Teststufen bauen die Anwendung und führen die Core-Tests sowie die isolierten
Fenster-, Tray- und Layouttests aus; der zweite Befehl erstellt das MSI.
Quellen und Build-Eingaben liegen unter `project/aoe-iv/`, Zwischenergebnisse unter
`build/aoe-iv/` und das fertige MSI unter `build/aoe-iv/delivery/`. Für einen Entwicklungsstart nach dem Build:

```powershell
.\build\aoe-iv\bin\AoE4-Cheat-Tasten\Release\net10.0-windows\win-x64\AoE4-Cheats.exe --show
```

Der lokale Release-Build braucht keine privaten Signierschlüssel oder GitHub-Secrets.
EXE und MSI sind gegenwärtig nicht Authenticode-signiert; es wird nichts installiert
oder veröffentlicht.

Details: [Entwicklung, Build und Release](docs/ENTWICKLUNG.md),
[Architektur und Eingabevertrag](docs/ARCHITEKTUR.md),
[Release-Notes](docs/RELEASE_NOTES.md) und [Änderungen](CHANGELOG.md).
Für Codebeiträge die Projektregeln in [AGENTS.md](../../AGENTS.md) beachten und relevante
Tests ausführen. Rückfragen und Vorschläge an die Projektverantwortlichen richten.

## Hilfe und Mitwirken

Die [Bedienungsanleitung](docs/BEDIENUNG.md) beschreibt Belegung, Datensicherung und Fehlerhilfe. Für Beiträge die [Projektregeln](../../agent-rules.json) beachten und relevante Prüfungen ausführen. Ein Issue-Tracker für das neue Monorepository ist noch nicht eingerichtet.

## Lizenz und Verantwortliche

Das Repository wird unter [PolaroidK](https://github.com/PolaroidK) verwaltet.
Eine Projektlizenz ist im Repository nicht festgelegt; eine Lizenzfreigabe ist offen.
