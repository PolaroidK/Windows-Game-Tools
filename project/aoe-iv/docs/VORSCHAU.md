# Vorschau wiederholen

Vom Repository-Stamm auf Windows mit dem .NET-10-SDK und PowerShell 7:

```powershell
$env:AOE4_CHEATS_VORSCHAU = "$PWD/build/aoe-iv/ui-preview"
dotnet test project/aoe-iv/tests/AoE4-Cheat-Tasten.UiTests -c Release --filter "FullyQualifiedName~HauptfensterTests"
Remove-Item Env:AOE4_CHEATS_VORSCHAU
```

Die Oberflächentests unter `project/aoe-iv/tests/AoE4-Cheat-Tasten.UiTests/` verwenden die echten WinForms-
Ansichten und den Overlay-Renderer mit der Standardbelegung und synthetischem
Spielstatus. Sie zeigen die Aufnahmefenster außerhalb des Desktops mit
`WS_EX_NOACTIVATE`, ändern den Vordergrund nicht und schreiben ausschließlich
unter `build/aoe-iv/`. Sie starten weder Spielerkennung noch Tastaturhooks, liest keine
persönlichen Einstellungen und verändert keinen Windows-Autostart. Der Autostart-Test
verwendet ausschließlich einen zufällig benannten Schlüssel unter
`HKCU\Software\AoE4-Cheats-Tests` und entfernt diesen anschließend wieder.

## Geprüfte Fälle

162 Overlay-Layouts decken beide Gruppen, 96/144/192 DPI, 50/100/200 % Größe,
8/11/24 pt und drei verfügbare Bildschirmflächen ab. Ein separater synthetischer
Tray-Ablauf prüft den unsichtbaren Start, Spielstart/-stopp, die eigenen Minimieren-/
Schließen-Knöpfe und das Freigeben der Hintergrunddienste. Windows-Nachrichten prüfen
Ziehfläche, Größenänderungsränder und Maximiergrenzen der eigenen Titelleiste.
Die Prüfung verfolgt den Mausweg zusätzlich durch die untergeordneten Titelleisten-
Container bis zum Hauptfenster beziehungsweise Fensterknopf und wiederholt ihn nach
Aktivierungs- und Deaktivierungsnachrichten. Beide Formen von `WM_NCCALCSIZE`
müssen die vollständige Clientfläche erhalten. Diese Nachrichtenprüfungen ersetzen
keine manuelle Abnahme des Ziehens und des Fokuswechsels auf dem sichtbaren Desktop.

Ein zusätzlicher Test startet die Testanwendung als eigenen Prüfprozess auf einem separaten
Windows-Desktop, ohne ihn sichtbar zu schalten. Dort bestimmt `WindowFromPoint` den
Fensterknopf; native `WM_LBUTTONDOWN`-/`WM_LBUTTONUP`-Nachrichten prüfen X und
Minimieren einschließlich Maus-Capture, wiederholtem Öffnen aus dem Tray und dem
Abbrechen modaler Dialoge. Das umgeht die Lücke von `PerformClick`, das keinen
gedrückten Mausknopf nachbildet. Geprüft werden auch Maximieren/Wiederherstellen,
Titelleisten-Doppelklick, Aktivierungswechsel zwischen zwei Fenstern und alle acht
Größenänderungsränder. Die nativen Windows-Schleifen für Verschieben und
Größenänderung werden auf diesem Desktop mit synthetischen Mausnachrichten
durchlaufen. Ein auf den eigenen Prüfthread begrenzter Nachrichtenfilter setzt dabei
auch `MSG.pt`, damit der Ablauf unabhängig von der tatsächlichen Desktop-Mausposition
bleibt. Die Größenänderung beginnt mit genügend Abstand zu den Bildschirmrändern,
auch auf kleinen CI-Desktops. Feste Dialoge bleiben bei Titelleisten-Doppelklick
normal groß und lassen sich weiterhin verschieben.

Beide Einstellungsseiten werden mit 100/150/200 % Layout- und Schriftvergrößerung
aufgenommen und auf abgeschnittene Inhalte geprüft; die Autostart-Auswahl muss beim
Seitenwechsel erhalten bleiben und sich wieder abschalten lassen. Die MainForm-Aufnahmen
zeigen die Standardgröße und ein kleines Fenster. Diese synthetische Vergrößerung
ersetzt keine Abnahme beim tatsächlichen Wechsel zwischen Monitoren mit unterschiedlicher DPI.

## Bilder übernehmen

Ohne `AOE4_CHEATS_VORSCHAU` entstehen alle Aufnahmen einschließlich
Tastenkürzel-Dialog in einem Prüfordner unter `build/aoe-iv/tests/`, den der Test
danach löscht. Mit der Variablen bleiben sie im angegebenen Ordner. Nach Sichtprüfung
die Bilder des Überblicks ersetzen:

```powershell
Copy-Item .\build\aoe-iv\ui-preview\aoe4-cheats-hauptfenster.png .\project\aoe-iv\docs\screenshots\aoe4-cheats-hauptfenster.png -Force
Copy-Item .\build\aoe-iv\ui-preview\einstellungen.png .\project\aoe-iv\docs\screenshots\aoe4-cheats-einstellungen.png -Force
Copy-Item .\build\aoe-iv\ui-preview\aoe4-cheats-overlay.png .\project\aoe-iv\docs\screenshots\aoe4-cheats-overlay.png -Force
```

Die Aufnahmen verwenden synthetische Daten und keine laufende Spielpartie. Derselbe
Test läuft in Teststufe 3 (Einheit `oberflaeche`); ein Fehler lässt ihn scheitern.
