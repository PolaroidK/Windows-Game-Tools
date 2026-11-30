# Änderungen

## 1.0 – Starter-Stand, aktualisiert am 13. November 2026

- Vollständigen Standard 7 in `agent-rules.json` übernommen; Herkunft und SHA-256 abgeglichen und den AGENTS.md-Verweis angepasst. Gültige Projektregeln bleiben erhalten, frühere Release-Freigaben sind als historische Einzelaufträge eingeordnet.
- Genau einen README-Einstieg beibehalten. Die Bedienungsanleitung heißt im Quellbestand `BEDIENUNG.md` und wird für den bestehenden Paketvertrag weiterhin als `README.md` installiert.
- Klonen, Entwicklungsstart, lokalen Release-Build und Fork-Konfiguration konkretisiert; `dist/` vollständig als erzeugte Ausgabe ignoriert und den leeren Platzhalter entfernt.
- Auf ausdrücklichen Auftrag alle Änderungen in einem einzigen Starter-Root-Commit für Version 1.0 zusammengeführt; `main`, `v1.0` und das aus demselben Stand geprüfte Release bleiben zusammengehörig.

## 1.0 – Starter-Release, aktualisiert am 11. November 2026

- Wirkungsloses X bei Mausklick behoben: Der eigene Fensterknopf nutzt den WinForms-Schließweg statt eines Windows-Systembefehls während aktiver Maus-Capture. Hauptfenster werden im Tray verborgen; modale Dialoge werden abgebrochen.
- Größenänderungsränder auch über untergeordneten Steuerelementen erreichbar gemacht.
- Unerwartete Zustandsänderung fester Dialoge bei Titelleisten-Doppelklick verhindert.
- Native Prüfungen für alle Fensterknöpfe, Titelleisten-Doppelklick, Fokuswechsel, Verschieben, Größenänderung und modale Dialoge auf einem separaten, unsichtbaren Windows-Desktop ergänzt.
- Verschieben über die eigene Titelleiste korrigiert: Der Rahmencontainer lässt die Maus bis zur Fenster-Ziehfläche durch.
- Natives Überzeichnen der dunkelblauen Titelleiste beim Fokuswechsel verhindert; die eigene Clientfläche bleibt in beiden Windows-Rahmenberechnungen erhalten.
- UI-Prüfungen für den Mausweg durch die Titelleisten-Container, wiederholte Fokuswechsel und den Tastenkürzel-Dialog ergänzt.

- Windows-Autostart bei neuen Installationen standardmäßig aus; weiterhin unter Einstellungen ein- und ausschaltbar. Updates übernehmen keine frühere Setup-Vorauswahl, die einen in der App abgeschalteten Autostart wieder aktivieren könnte.
- Helle Registerflächen und doppelte Rahmen der Zahlenfelder in den Einstellungen behoben.
- Eigene dunkelblaue Titelleiste mit goldenen Fensterknöpfen für Hauptfenster, Einstellungen und Tastenkürzel-Dialog ergänzt.
- Isolierte Prüfungen für Autostart und beide Einstellungsseiten erweitert.

### Enthaltene Überarbeitung vom 10. November 2026

- Standardstart im Infobereich, auch bei wiederholten Hintergrundstarts. Das Hauptfenster öffnet sich nur über das Tray, das Startmenü oder `--show`.
- Die frühere Autostart-Vorauswahl ist durch die oben beschriebene Standardeinstellung aus ersetzt.
- Autostart-Konfiguration vor der Einzelexemplarprüfung ausführen, damit ein laufendes Tool die Setup-Konfiguration nicht verschluckt oder sein Fenster öffnet.
- Dunkelblaue Tabelle und Spiel-Overlay mit goldenen Tastenkappen, klareren Abständen und getrennter zweiter Gruppe überarbeitet.
- Isolierten UI-Aufnahmeweg und Prüfungen für Tray-Lebenszyklus und Overlay-Skalierung ergänzt. Programm- und Setup-Version bleiben 1.0.
- Gemeinsamen Projektstandard vollständig in `agents-rules.json` übernommen und auf Version 5 aktualisiert; projektspezifische Regeln erhalten.
- Frühere Stände auf ausdrücklichen Nutzerauftrag zu einem Starter-Commit mit Version 1.0 zusammengefasst; vorangegangene Remote-Regeln und Artefaktbereinigung integriert.
- Installer-Prüfung auf isoliertem GitHub-Runner sowie zehn synthetische Fälle für Artefakt-Aufbewahrung, parallele und wiederholte Läufe ergänzt.

### Enthaltene Grundlage vom 7. November 2026

- Vorhandene Anwendung mit zeichenweiser Cheat-Eingabe, Hotkeys und Overlay als Starter-Release 1.0 bereitgestellt.
- README mit vorhandenem zentriertem IV-Icon, Download, Installation, Schnellstart und Hilfe neu geordnet.
- Mitinstallierte Bedienung von Architektur-, Build- und Release-Referenzen getrennt.
- .NET-Zwischenergebnisse nach `build/` verlegt; fertiges Setup bleibt unter `dist/`.
- Projektregeln, Buildbefehle und GitHub-Prüfung an die tatsächlichen Pfade angepasst.
- Warteschlangen-Tests für schnelle Hotkeys, Fokusverlust und Eingabefehler mit expliziten Testbarrieren von der Rechnergeschwindigkeit unabhängig gemacht.

Diese Standardisierung verändert keine Cheat-Belegung oder Spiellogik.
