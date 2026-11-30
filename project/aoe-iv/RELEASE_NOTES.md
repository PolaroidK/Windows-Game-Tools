AoE4-Cheats 1.0 – Starter-Release für Windows x64.

- Standardstart im Tray; das Hauptfenster öffnet sich ausdrücklich über Tray oder Startmenü.
- Windows-Autostart bei neuen Installationen standardmäßig aus; jederzeit in den Einstellungen ein- und ausschaltbar. Updates aktivieren keine frühere Setup-Auswahl erneut.
- 17 Cheat-Belegungen mit anpassbaren Hotkeys und zeichenweiser Eingabe ohne Zwischenablage.
- Dunkelblaue Tabelle und Spiel-Overlay mit goldenen Tastenkappen, klaren Abständen und zwei Gruppen.
- Eigene dunkelblaue Titelleiste mit goldenen Schaltflächen für Minimieren, Maximieren/Wiederherstellen und Schließen; Einstellungen ohne helle Registerflächen und doppelte Zahlenfeldrahmen.
- X bei Mausklick, Verschieben, Größenänderungsränder und Darstellung nach Fokuswechsel korrigiert. Dialoge bleiben bei Titelleisten-Doppelklick fest groß und schließen über X ohne Speichern.
- Vollständigen Repository-Standard 7 lokal übernommen: `AGENTS.md` verweist auf `agent-rules.json`; ein einziger README-Einstieg mit separater Bedienungsanleitung und dokumentiertem lokalen Release-Weg.
- Eigenständiger Windows-Installer mit enthaltener .NET-Laufzeit und Bedienungsanleitung.
- 111 Core-Tests, 162 Overlay-Layouts, beide Einstellungsseiten mit vergrößerter Schrift und Oberfläche sowie Autostart und Fensterrahmen isoliert geprüft. Ein eigener Windows-Prüfdesktop deckt Mausklicks auf alle Fensterknöpfe, Fokuswechsel, Verschieben, Größenänderung und modale Dialoge ab. GitHub Actions prüft zusätzlich Installation, die installierten Fensterknöpfe, Tray-Start, Updates und Deinstallation; Programm und Setup bleiben auf Version 1.0.

Installation nach `%ProgramFiles%\AoE4-Cheats`; persönliche Daten bleiben unter
`%LOCALAPPDATA%\AoE4-Cheats` und bei einer Deinstallation erhalten.
Das Setup benötigt Administratorrechte. Eine Partie mit aktivierten Cheats ist
für die Nutzung erforderlich. Eine neue Abnahme im laufenden Spiel wurde nicht durchgeführt.
