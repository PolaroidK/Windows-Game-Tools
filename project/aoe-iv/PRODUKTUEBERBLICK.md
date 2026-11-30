<p align="center">
  <img src="AoE4-Cheat-Tasten/Assets/App.png" alt="AoE4-Cheats – IV-Tastenicon" width="180">
</p>

# AoE4-Cheats
![Windows](https://img.shields.io/badge/Platform-Windows-0078D6?logo=windows&logoColor=white) ![C# / .NET 10](https://img.shields.io/badge/C%23%20%2F%20.NET%2010-512BD4?logo=dotnet&logoColor=white) ![WinForms](https://img.shields.io/badge/UI-WinForms-512BD4?logo=windows&logoColor=white) 


AoE4-Cheats ist eine deutsche Windows-App für Spieler von **Age of Empires IV**,
die Cheats bequem per Tastenkürzel eingeben möchten. Sie öffnet den Spielchat,
tippt den gewählten Cheat Zeichen für Zeichen und sendet ihn mit Enter ab.
Eine einblendbare Übersicht zeigt die Belegung direkt über dem Spielfenster.

## Vorschau

Das Hauptfenster zeigt die 17 vorbelegten Cheats und ihre Tastenkürzel.

![AoE4-Cheats-Hauptfenster mit der unveränderten Beispielbelegung](docs/screenshots/aoe4-cheats-hauptfenster.png)

Die Vorschau zeigt Version 1.0 mit synthetischer Standardbelegung.

<details>
<summary>Einstellungen mit eigener Titelleiste ansehen</summary>

![Dunkle Einstellungen mit goldener Titelleiste und ausgeschaltetem Windows-Autostart](docs/screenshots/aoe4-cheats-einstellungen.png)

</details>

<details>
<summary>Überarbeitetes Spiel-Overlay ansehen</summary>

Die Standardbelegung direkt aus dem Overlay-Renderer mit synthetischen Daten:

![Overlay mit goldenen Tastenkappen und zehn Cheats der ersten Gruppe](docs/screenshots/aoe4-cheats-overlay.png)

</details>

## Was die App bietet

- 17 vorbelegte Cheats, darunter Rohstoffe, sofortiges Bauen und das Aufdecken der Karte.
- Eigene Tastenkombinationen mit Konfliktprüfung; Strg oder Alt als gemeinsamer Modifier.
- Klickdurchlässiges Overlay mit zwei Gruppen und anpassbarer Position, Größe und Schrift.
- Standardstart im Infobereich; Windows-Autostart standardmäßig aus und in den Einstellungen schaltbar.
- Dunkelblaue Fenster mit goldenen Fensterknöpfen; das Hauptfenster lässt sich verschieben, vergrößern, maximieren und wiederherstellen.
- Persönliche Belegungen und Einstellungen im Benutzerprofil; die Zwischenablage bleibt unangetastet.

## Herunterladen und installieren

Voraussetzungen sind **Windows x64** und Age of Empires IV. Im Spiel muss eine
Partie mit aktivierten Cheats laufen. Die .NET-Laufzeit ist im Programm enthalten;
für die Nutzung ist kein SDK erforderlich. Das Setup benötigt Administratorrechte.

1. [AoE4-Cheats-Setup.exe aus Release 1.0 herunterladen](https://github.com/PolaroidK/Windows-AoE-IV/releases/download/v1.0/AoE4-Cheats-Setup.exe).
   Das Repository und seine Downloads sind privat und setzen eine GitHub-Zugriffsberechtigung voraus.
2. Das Setup ausführen und die Windows-Abfrage bestätigen. Es installiert fest
   nach `%ProgramFiles%\AoE4-Cheats` und legt einen Startmenü-Eintrag an.
3. Die App bleibt beim Start im Infobereich.
   Das Hauptfenster lässt sich ausdrücklich über das Tray-Icon oder Startmenü öffnen.
   Der Windows-Autostart ist bei neuen Installationen aus.
   Er kann im Setup oder später unter **Einstellungen → Eingabe und Autostart** aktiviert werden.

Versionshinweise und die Auslieferungsdatei stehen im
[Starter-Release 1.0](https://github.com/PolaroidK/Windows-AoE-IV/releases/tag/v1.0).
Bei einem lokalen Build liegt das Setup unter `build/aoe-iv/delivery/AoE4-Cheats-Setup.exe`.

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

## Einstellungen und Hilfe

Vor dem ersten Start sind keine Konfigurationsdateien anzulegen. In den
Einstellungen lassen sich Eingabepausen, Autostart und Overlay ändern.
Eigene Daten liegen unter `%LOCALAPPDATA%\AoE4-Cheats`, getrennt von den Programmdateien.

Wenn das Overlay verdeckt wird, im Spiel **Randloses Fenster** verwenden.
Bei ausgelassenen Zeichen die Eingabepausen erhöhen. Läuft das Spiel mit
Administratorrechten, kann auch die App entsprechend erhöhte Rechte benötigen;
die Statusleiste weist auf diesen Konflikt hin.

- [Bedienungsanleitung mit vollständiger Cheat-Belegung, Datensicherung und Fehlerhilfe](AoE4-Cheat-Tasten/BEDIENUNG.md)
- [Fehler melden oder Änderungen vorschlagen](https://github.com/PolaroidK/Windows-AoE-IV/issues): App-Version, Spielplattform und reproduzierbare Schritte nennen.

## Entwickeln und mitwirken

Für einen vollständigen Build werden Windows, das **.NET-10-SDK** und
**Inno Setup ab 6.3** sowie Git benötigt. Das private Repository setzt beim Klonen
eine Zugriffsberechtigung voraus; NuGet muss für Restore erreichbar sein.
Mit den deklarierten Werkzeugen:

```powershell
cd Windows-Game-Tools
.\project\aoe-iv\Build.ps1
```

Das Skript baut die Anwendung, führt die Core-Tests und die isolierten Fenster-,
Tray- und Layoutprüfungen aus und erstellt das Setup.
Quellen und Build-Eingaben liegen unter `project/aoe-iv/`, Zwischenergebnisse unter
`build/aoe-iv/` und das fertige Setup unter `build/aoe-iv/delivery/`. Für einen Entwicklungsstart nach dem Build:

```powershell
.\build\aoe-iv\bin\AoE4-Cheat-Tasten\Release\net10.0-windows\win-x64\AoE4-Cheats.exe --show
```

Der lokale Release-Build braucht keine privaten Signierschlüssel oder GitHub-Secrets.
EXE und Setup sind gegenwärtig nicht Authenticode-signiert; es wird nichts installiert
oder veröffentlicht. Hinweise zu eigenen Forks stehen im Release-Verfahren.

Details: [Entwicklungs- und Buildanleitung](docs/entwicklung.md),
[Architektur und Eingabevertrag](docs/architektur.md),
[Release-Verfahren](docs/release.md) und [Änderungen](CHANGELOG.md).
Für Codebeiträge die Projektregeln in [AGENTS.md](../../AGENTS.md) beachten und relevante
Tests ausführen. Rückfragen und Vorschläge können über den Issue-Tracker erfolgen.

## Verantwortliche und Lizenz

Das Repository wird unter [PolaroidK](https://github.com/PolaroidK) verwaltet.
Eine Projektlizenz ist im Repository nicht festgelegt; eine Lizenzfreigabe ist offen.
