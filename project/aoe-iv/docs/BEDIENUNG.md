# AoE4-Cheats – Bedienungsanleitung

AoE4-Cheats ist eine deutsche Windows-App für Age of Empires IV. Sie tippt
17 vorbereitete Cheats über anpassbare Tastenkürzel und zeigt deren Belegung
auf Wunsch direkt über dem Spielfenster. Die Zwischenablage bleibt unverändert.

## Installation und erster Cheat

1. Das Windows-Installationspaket `AoE4-Cheats-<Version>.msi` ausführen.
   Windows x64 und Administratorrechte werden benötigt; die .NET-Laufzeit ist enthalten.
   Eine Installation mit dem früheren Setup (bis Version 1.0) wird dabei still entfernt; persönliche Daten bleiben erhalten.
2. Der feste Installationsordner ist `%ProgramFiles%\Solvex\AoE4-Cheats`.
   Der Windows-Autostart im Infobereich ist standardmäßig aus und lässt sich in den Einstellungen
   aktivieren; ein Autostart des früheren Setups wird übernommen. Bei einer stillen Installation
   richtet `msiexec /i AoE4-Cheats-<Version>.msi AUTOSTART=1` ihn direkt ein.
   Zum Anzeigen des Hauptfensters **AoE4-Cheats** im Startmenü oder das Tray-Icon öffnen.
3. In Age of Empires IV eine Partie mit aktivierten Cheats starten und den Chat schließen.
4. Das Spielfenster in den Vordergrund holen und **Strg + Numpad 1** drücken.
   Die App öffnet den Chat, tippt `smorgasbord` und sendet Enter.

Hotkeys sind nur im Vordergrund der unterstützten Spielprozesse aktiv:
`RelicCardinal.exe` (Steam) und `RelicCardinal_ws.exe` (Microsoft Store/Xbox).
Enter muss im Spiel weiterhin den Chat öffnen. Das Programm holt das Spiel
nicht selbst in den Vordergrund.

## Tastenkürzel anpassen

In der Tabelle auf das Tastenkürzel klicken, die Erfassung im Dialog anklicken,
die neue Kombination drücken und speichern. Doppelte, reservierte oder von
anderen Programmen belegte Kombinationen werden gemeldet. Ziffernblock und
obere Zahlenreihe sind verschiedene Tasten. Num-Lock kann ein- oder ausgeschaltet
sein; linkes und rechtes Shift werden unterstützt. F12, Alt+F4 und Kombinationen
mit der Windows-Taste können nicht zugewiesen werden.

Unter **Einstellungen → Overlay und Hotkeys** kann der gemeinsame Modifier von
Strg auf Alt geändert werden. Eigene Tasten und Shift-Gruppen bleiben dabei erhalten.

## Standardbelegung

| Tastenkürzel | Wirkung | Cheat |
|---|---|---|
| Strg+Numpad 1 | 100.000 von allen Rohstoffen | smorgasbord |
| Strg+Numpad 2 | Sofort bauen, forschen und produzieren | inna jiffy |
| Strg+Numpad 3 | Auswahl zur Mausposition teleportieren | zeleport |
| Strg+Numpad 4 | Photon-Man-Einheit erzeugen | photon man |
| Strg+Numpad 5 | Maximales Bevölkerungslimit | king size beds |
| Strg+Numpad 6 | Einheiten und Gebäude unverwundbar | anti-poke |
| Strg+Numpad 7 | 100.000 Stein | take it for granite |
| Strg+Numpad 8 | 100.000 Gold | i have an app idea |
| Strg+Numpad 9 | 100.000 Nahrung | full meal deal |
| Strg+Numpad 0 | 100.000 Holz | knock on wood |
| Strg+Shift+Numpad 1 | Karte aufdecken/verbergen | it is known |
| Strg+Shift+Numpad 2 | Kriegsnebel entfernen | it was known |
| Strg+Shift+Numpad 3 | Sofort ins nächste Zeitalter | age me up scotty |
| Strg+Shift+Numpad 4 | Je eine Kern-Einheit erzeugen | at the core |
| Strg+Shift+Numpad 5 | Ausgewählte Einheiten konvertieren | one of us |
| Strg+Shift+Numpad 6 | Schafe in Wölfe verwandeln | big bad sheep |
| Strg+Shift+Numpad 7 | Spieloberfläche ein-/ausblenden | minimally minimal |

## Overlay, Einstellungen und Infobereich

Strg mindestens 250 ms halten: Die erste Gruppe erscheint als klickdurchlässige
Übersicht. Zusätzlich Shift halten zeigt die zweite Gruppe. Loslassen blendet
die Übersicht aus; ein gesendeter Cheat wird 1,5 Sekunden hervorgehoben.
Ein Fokuswechsel aus dem Spiel entfernt das Overlay einschließlich Hervorhebung.
Bei gewähltem Alt-Modifier gilt dasselbe mit Alt.

In **Einstellungen → Overlay und Hotkeys** lassen sich Haltezeit (0–3.000 ms),
Ecke, Größe (50–200 %), Transparenz (0–80 %) und Schriftgröße (8–24 pt) ändern.
Im exklusiven Vollbild kann das Overlay verdeckt werden; dann **Randloses Fenster** verwenden.

Unter **Eingabe und Autostart** sind die Eingabepausen und der persönliche
Windows-Autostart mit **Mit Windows im Infobereich starten** ein- und ausschaltbar.
Die Auswahl mit **Speichern** übernehmen. Bei einer neuen Installation ist Autostart aus.
Updates aktivieren ihn nicht aufgrund einer früheren Setup-Auswahl erneut;
ein bereits aktiver Autostart bleibt erhalten, bis er abgeschaltet wird. Die Standardpausen sind 50 ms nach dem Öffnen
des Chats, 10 ms zwischen Zeichen, 8 ms Tastendruckdauer und 35 ms nach dem Absenden.
Bei ausgelassenen Zeichen oder Enter-Tasten die Pausen erhöhen.

Das × und Minimieren verbergen das Fenster im Infobereich. Ein Doppelklick auf
das Tray-Icon oder dessen Menü öffnet es wieder. **Beenden** schließt die App
vollständig. Ohne Argumente und mit `--minimized` startet die App direkt im
Infobereich. Ein erneuter Hintergrundstart lässt das Hauptfenster verborgen.
`--show` öffnet es ausdrücklich; diese Option verwendet die Startmenü-Verknüpfung.
Der Windows-Autostart verwendet `--minimized` für den aktuellen Benutzer.
Der Spielstart wird im Hintergrund erkannt und öffnet kein Hauptfenster.
Die eigene dunkelblaue Titelleiste bietet Minimieren, Maximieren/Wiederherstellen
und Schließen. Das Hauptfenster lässt sich an Rändern und Ecken vergrößern und
an der Titelleiste verschieben. Ein Doppelklick auf die Titelleiste maximiert es
oder stellt die vorherige Größe wieder her. In den Einstellungen und im
Tastenkürzel-Dialog bricht **×** den Dialog ohne Speichern ab; diese Dialoge
lassen sich verschieben und behalten ihre feste Größe.

## Persönliche Daten und Updates

Vor dem ersten Start ist keine Konfiguration nötig. Belegungen, Einstellungen
und Log liegen unter `%LOCALAPPDATA%\de.solvex.aoe4cheats`: `hotkeys.json`, `settings.json`
und `AoE4-Cheats.log`. Programmdateien liegen getrennt unter Programme.
Nach manueller Bearbeitung einer JSON-Datei die App neu starten.

Beide JSON-Dateien werden atomar ersetzt. Ungültige Dateien werden als `*.bak`
gesichert, bevor Standardwerte verwendet werden. Der bis Version 1.0 genutzte
Ordner `%LOCALAPPDATA%\AoE4-Cheats` wird beim ersten Start vollständig an den
neuen Ort verschoben, ebenso wird ein Autostart-Eintrag auf die neue Kennung
umgestellt. Daten aus noch älteren EXE-Ordnern oder Benutzerinstallationen
werden kopiert; bereits vorhandene neue Daten werden nicht überschrieben.

Alte Hotkey-Dateien der Schemaversionen 1 und 2 werden gesichert und einmalig
auf die Standardreihenfolge der Schemaversion 3 umgestellt. Eigene Belegungen
in Version 3 bleiben erhalten. Die aktuelle Fassung führt die Eingabe
ausschließlich zeichenweise; alte Optionen zur Zwischenablage werden nach
Sicherung entfernt. Andere Einstellungen bleiben erhalten. Diese Datenformate
sind unabhängig von der sichtbaren Programmversion.

Das Log protokolliert Cheat-Eingaben, Dauer und Fehler; ab 2 MiB wird die letzte
Datei als `.log.1` aufbewahrt. Bei einer Deinstallation bleiben persönliche Daten erhalten.

## Fehlerhilfe

- **Nichts passiert:** Spiel in den Vordergrund holen, Cheats für die Partie
  aktivieren und prüfen, ob ein Hotkey-Konflikt oder Rechtehinweis angezeigt wird.
- **Zeichen fehlen:** Chat schließen und Eingabepausen erhöhen. Ein Fokusverlust
  bricht die Eingabe ab und verwirft wartende Cheats. Ein bereits geöffneter Chat
  kann dabei offen bleiben; vor dem nächsten Versuch manuell schließen.
- **Rechtekonflikt:** Wenn das Spiel erhöht läuft und die Statusleiste auf UIPI
  hinweist, die App ebenfalls über **Als Administrator ausführen** starten.
- **Overlay fehlt:** Randloses Fenster wählen und Modifier lange genug halten.
- **Fenster verschwunden:** Das Tray-Icon im Infobereich öffnen.

Weitere Hilfe und Vorschläge an die Projektverantwortlichen richten. App-Version, Plattform und reproduzierbare Schritte nennen; persönliche Daten vor dem Weitergeben eines Logs entfernen.

## Mitwirkung, Verantwortliche und Lizenz

Das Repository wird unter [PolaroidK](https://github.com/PolaroidK) verwaltet.
Beiträge und Rückfragen mit den Projektverantwortlichen abstimmen. Entwickler finden Build- und Architekturhinweise im Produktbereich des Monorepositories Windows-Game-Tools.
Im Repository ist keine Projektlizenz festgelegt; eine Lizenzfreigabe ist offen.
