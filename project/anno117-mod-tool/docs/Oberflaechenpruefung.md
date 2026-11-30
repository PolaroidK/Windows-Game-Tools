# Oberflächenprüfung der Windows-Ausgabe 1.0

Aktuelle erneute Prüfung: 14. November 2026. Release-Build mit null Warnungen und Fehlern, 62 Kern- und 13 WPF-Prüfungen, ausschließlich selbst erzeugte Daten und isolierte Profile. Die WPF-Layouts werden bei 1060 × 740, 1280 × 850 und 1600 × 1000 geprüft. Die native Setup-Abnahme umfasst zusätzlich den Start der installierten EXE und vier Rücksicherungsfälle. Die [Vorschau](Vorschau.md) zeigt den tatsächlich erzeugten synthetischen Mod-Patch. Keine erneute Analyse der persönlichen Spielinstallation und keine Ingame-Abnahme.

## Frühere fachliche Beobachtungen

Die folgenden datierten Beobachtungen bleiben als fachlicher Kontext erhalten. Die damaligen Original-Spiel- und Moddaten wurden bei der aktuellen Standardumsetzung nicht erneut eingelesen.


Prüfdatum: 5. November 2026. Geprüft wurden die portable Windows-EXE und die WPF-Layouts. Die Spielarchive und installierten Mods wurden dabei nur gelesen; Speicherprüfungen erfolgten in einem getrennten lokalen Testprojekt unter `build/anno117-mod-tool/ui-checks/`.

| Ansicht oder Ablauf | Ergebnis |
|---|---|
| Mod erstellen | Deutsche Auswahlwerte, gleiche Feldhöhen, feste Checkbox-Ausrichtung, vollständig erreichbare Erstellen-Schaltfläche. Bei 1060×740 und 1280×850 ohne Formular-Scrollbalken geprüft. |
| GUID-Suche und Asset-Reiter | Deutsche Namen, Suchergebnis und eigener Reiter sichtbar. Der ausgewählte Reiter hat dunkle Schrift auf Gold; Inhaltsschrift bleibt hell. |
| Asset-Einstellungen | Lange Rollen und Bezeichnungen umbrechen. Kein horizontaler Scrollbalken; vertikaler Bildlauf bei vielen Einträgen. Bei Mindestgröße und maximiertem Fenster geprüft. |
| Technische Eigenschaften | Häkchen, Rahmen und Text bleiben in einer Linie. Technische Einträge und die dunkle vertikale Scrollleiste werden angezeigt. |
| Original-XML und Datenherkunft | Lesbarer Kontrast, erreichbare Reiter und Quellangaben. XML darf für lange Zeilen weiterhin horizontal scrollen. |
| Änderungsassistent | Einstieg über Asset-Auswahl, deutsche Aktionsbezeichnungen statt Datensatzdarstellung, optionale XML-Details, Vorschau oben ausgerichtet. Ohne Ziel ist Speichern gesperrt. |
| Neues Asset: Privat | Bereich 2.001.000.000–2.001.009.999, nächste freie GUID als Vorschau, Speichern erst nach Vorlagenwahl und deutschem Namen. |
| Neues Asset: Veröffentlichen | Live-Abfrage der Community-Liste. Für BerlinAlexK93 kein Eintrag gefunden; Hinweis zur Reservierung und gesperrtes Speichern. Einen vorhandenen Beispielblock ausschließlich lesend geprüft; keine fremde Reservierung verwendet. Rückmeldung bleibt über den Schaltflächen sichtbar. |
| Speichern und Editor | Neues Asset und beide Sprachdateien gespeichert; das Ergebnis wird sofort im Editor angezeigt. Der bisherige Fehler mit einer ausgewählten, aber leeren Datei ist behoben. |
| Installierte Mods und Prüfergebnisse | Tabellen, Schaltflächen und dunkle Scrollleisten visuell geprüft. Keine Änderung an installierten Mods durchgeführt. |

## Tatsächlicher Speichertest

Gabrias (160093) wurde als Vorlage ausgewählt. Die Vorschau zeigte zunächst 2001000000. Anschließend wurde diese ID in einer zusätzlichen lokalen Testdatei belegt. **Asset als Mod speichern** prüfte erneut und verwendete 2001000001. Im nächsten Dialog wurde 2001000002 angeboten. Die deutsche Namensdatei und die englische Datei mit deutschem Ersatznamen enthielten dieselbe `LineId` 2001000001. Abbrechen einer weiteren Vorschau erzeugte kein weiteres Asset.

Die vorherige geführte Bonusänderung verwendet weiter Ziel-GUID 160094 und den Pfad `/Values/FactoryUpgrade/AdditionalOutput/Item/Amount`. Das neue Asset wird separat von 160093 abgeleitet; keine dieser bestehenden GUIDs wird umnummeriert.

## Automatisierte Ergänzung

Release-Build: keine Warnungen und keine Fehler. **60 Kernprüfungen und 11 WPF-Oberflächenprüfungen** bestanden. Layoutgrößen: 1060×740, 1280×850 und 1600×1000; zusätzlich native Mindestgröße und maximierte Ansicht visuell geprüft. Die Prüfungen decken auch Reiter-Wiederverwendung, Schließen ohne Verlust der Suche, fehlendes horizontales Scrollen und richtige Bonus-GUIDs ab.

Dies bestätigt die geprüften Ansichten und Abläufe auf dem verwendeten Windows-Arbeitsplatz. Andere DPI-Einstellungen und Monitore sowie das Verhalten neuer Assets im Spiel benötigen eigene Prüfungen. Die Erzeugung einer Variante ergänzt noch keine Baumenü- oder Händlerzuordnung.
