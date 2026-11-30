# Architektur und Eingabevertrag

## Struktur

```text
AoE4-Cheat-Tasten/
  Core/       Eigenes net10.0-Projekt: Katalog, Belegung, Overlay-Zustand, Einstellungen, Warteschlange
  Input/      Schnittstellen, Scancodes, ModifierWatcher, zentrale P/Invokes
  Game/       Schnittstelle und Erkennung von Prozess, Fokus und Rechten
  Hotkeys/    Schnittstelle, Registrierungen und physische Tastenerfassung
  Logging/    Datei-Logging
  Startup/    Autostart des aktuellen Benutzers
  UI/         Formulare, OverlayForm/Renderer/Controller, Design, Tray und Anwendungssteuerung
  Assets/     Eigenes Icon als SVG, PNG und ICO sowie Exportskript
  Program.cs  Start und Konstruktor-Injektion
  installer.iss
AoE4-Cheat-Tasten.Tests/
tools/UiPreview/  Isolierte UI-, Tray- und Overlay-Prüfungen und Vorschauaufnahmen
```

`Core` referenziert ausschließlich .NET und benötigt weder WinForms noch Windows. Die Verträge `Input/IInputSender.cs`, `Game/IGameDetector.cs` und `Hotkeys/IHotkeyService.cs` werden in dieses Projekt eingebunden; sie enthalten keine P/Invokes oder Windows-Typen. Die Desktop-App referenziert den Core. `CheatRunner` wird auf einem einzelnen SynchronizationContext verwendet, in der App auf dem STA-UI-Thread. Die Oberfläche bleibt während Pausen und der Warteschlange bedienbar. `MainForm.cs` stellt nur UI dar und leitet Ereignisse weiter; `ApplicationController` verbindet die Dienste.

Das xUnit-Projekt referenziert nur den Core und ersetzt die Eingabe und Spielerkennung durch Test-Doubles. Es prüft Katalog, Standardbelegung, Konflikte, Migration, Overlay-Einstellungen, Haltezeit, Gruppenwechsel, Hervorhebung, Validierung, Dateisicherung, Laden/Speichern, Warteschlange, Fokusverlust, Abbruch, Fehlerbehandlung und das Aufräumen der Eingabesitzung. Die Tests bedienen kein laufendes Spiel und verändern keinen Autostart.


## Eingabe und Fokus

- `ScancodeInputSender` öffnet den Chat mit Enter, sendet jedes Zeichen und
  schließt mit Enter ab. `VkKeyScanEx` und `MapVirtualKeyEx` verwenden das
  Tastaturlayout des Spielfensters; `SendInput` überträgt Scancodes.
- Gedrückte Modifier werden vor eigenen Tastendrücken gelöst. Eigene Eingaben
  werden auch bei Abbruch freigegeben; die Zwischenablage wird nicht verwendet.
- Eine Warteschlange serialisiert schnelle Hotkeys. Fokusverlust bricht die
  aktive Eingabe ab und verwirft wartende Cheats. Vor jedem Tastendruck wird der
  Zielprozess erneut geprüft; das Programm erzwingt keinen Fokuswechsel.
- Fokusereignisse und eine zusätzliche Prüfung jede Sekunde aktualisieren die
  Hotkeys. `RegisterHotKey` prüft externe Konflikte. Physische Tastaturhooks
  laufen ausschließlich im eigenen Prozess und nur bei AoE IV im Vordergrund.
- Ein erhöhtes Spiel bei nicht erhöhter App führt zu einem UIPI-Hinweis. Es gibt
  keine DLL-Injektion und keinen Hook im Spielprozess.

## Overlay und Gestaltung

Das Overlay verwendet `WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW |
WS_EX_NOACTIVATE`, aktiviert sich nicht und folgt dem Spielfenster. PMv2-DPI
und negative Monitorkoordinaten werden berücksichtigt. Einen Hotkey zum
dauerhaften Ein-/Ausblenden gibt es nicht.

Das vorhandene IV-Icon gilt für EXE, Taskleiste, Tray, Dialoge, Overlay, Setup und
Uninstaller. Die Quelle liegt unter `project/aoe-iv/AoE4-Cheat-Tasten/Assets/App.svg`;
`Generate-Icon.ps1` erzeugt ICO und PNG. Die Standardisierung ändert weder
Grafik noch Oberflächengestaltung. Der Starter-Funktionsstand vom
10. November 2026 überarbeitet Tabelle und Overlay bei unveränderter Belegung.

Ohne Argumente startet die App im Tray. Nur `--show`, das Tray-Menü oder ein
Doppelklick auf das Tray-Icon öffnen das Hauptfenster. Die Startmenü-Verknüpfung
verwendet `--show`; Windows-Autostart verwendet weiterhin `--minimized`.
Ein zweiter Hintergrundstart signalisiert dem laufenden Exemplar keine Aktivierung.
Die Setup-Autostart-Konfiguration wird vor der Einzelexemplarprüfung verarbeitet.

## Referenzen

- [RegisterHotKey](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-registerhotkey)
- [SendInput und UIPI](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendinput)
- [Scancodes](https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-keybdinput)
- [Entwicklung und Builds](entwicklung.md)
