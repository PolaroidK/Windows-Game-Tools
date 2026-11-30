# GUID-Bereiche für Anno 117

Geprüfter Quellenstand: **5. November 2026**.

| Verwendung | Bereich |
|---|---:|
| Sicherer Gesamtbereich für Modding-GUIDs | 1.337.471.142–2.147.483.647 |
| Private, unveröffentlichte neue Inhalte | 2.001.000.000–2.001.009.999 |
| Neue Inhalte zur Veröffentlichung | Eigener reservierter Block innerhalb des Gesamtbereichs |

Innerhalb des Gesamtbereichs sind bereits Blöcke an andere Modder und Sonderzwecke vergeben. Für veröffentlichte neue Inhalte muss ein eigener freier Block in der Community-Liste reserviert werden. Die Liste empfiehlt anfangs 1.000 GUIDs, wenn der tatsächliche Bedarf noch nicht bekannt ist. Die Anwendung nimmt selbst keine Reservierung vor.

Beim Ändern eines bereits existierenden Gebäudes, Schiffes oder anderen Assets wird dessen vorhandene GUID als Patchziel verwendet. Sie darf auch unterhalb des Modding-Bereichs liegen. Eine eigene neue GUID ist für solche Werteänderungen nicht erforderlich.

Für neue Texte verwendet Anno 117 `LineID` statt der früheren Text-GUID. Die Modloader-Dokumentation empfiehlt auch dafür den sicheren Modding-Bereich. Deutsche und andere Sprachdateien können denselben reservierten Textschlüssel verwenden.

Die Strukturprüfung meldet neue inline definierte Assets außerhalb des sicheren Bereichs als Hinweis. Bestehende Mod-GUIDs werden niemals automatisch umnummeriert, da sie in Spielständen und anderen Referenzen verwendet werden können.

## Automatische Vergabe im Mod Studio

Unter **Projekt bearbeiten → Neues Asset** eine Vorlage und einen deutschen Namen wählen. Die App erstellt eine abgeleitete Variante mit eigener GUID und deutschen sowie englischen Namensdateien. Ohne englischen Namen wird dort ebenfalls der deutsche Name eingetragen. GUID und `LineId` des Namens verwenden dieselbe Kennung.

- **Privat verwenden:** automatische Vergabe im festen Privatbereich aus der Tabelle.
- **Veröffentlichen:** Die App lädt die aktuelle Community-Liste direkt von GitHub und sucht nach deinem Moddernamen. Nur ein für diesen Namen eingetragener Block wird angeboten. Bei mehreren Blöcken einen auswählen und die eigene Zuordnung bestätigen. Ohne Eintrag führt **Bereich reservieren** zur Community-Liste. Eine öffentliche Reservierung wird nicht automatisch angelegt.

Die Anzeige der nächsten freien GUID ist eine unverbindliche Vorschau. Erst **Asset als Mod speichern** prüft die Belegung erneut und schreibt die Kennung mit dem Asset ins Quellprojekt. Abbrechen und fehlgeschlagene Speichervorgänge verbrauchen keine ID. Mehrere Instanzen des Mod Studios werden während des Speicherns gegeneinander gesperrt.

Die Prüfung liest den eingestellten Benutzer-Modordner, den Modordner der Spielinstallation, den Projektordner sowie das aktuelle Projekt und dessen übergeordneten Ordner. Auch deaktivierte Mods, verschachtelte Sammlungen, XML-Includes, GUID-Verweise, Text-IDs und numerische Bereichsselektoren werden berücksichtigt. Nicht reguläres XML wird vollständig als Text auf Kennungen geprüft. Nicht lesbare Dateien verhindern die Vergabe. Unterordner für Caches, Sicherungen, Git und Build-Ausgaben werden ausgelassen. Der Tooltip der Vorschau nennt die einbezogenen Ordner.

Die Prüfung erkennt lokal vorhandene numerische Kennungen. Sie kann entfernte Mods, zur Laufzeit berechnete IDs und Änderungen durch andere Programme nach der Prüfung nicht global ausschließen. Deshalb bleibt der eigene Community-Block für Veröffentlichungen erforderlich. Werden Assets und alle ihre lokalen Kopien manuell gelöscht, können deren IDs wieder als frei erscheinen; für Spielstand-Kompatibilität bestehende Kennungen aufbewahren.

Ein neues Asset wird angelegt und benannt. Die Zuordnung zu einem Baumenü, Händler oder Beutepool wird dadurch noch nicht automatisch ergänzt. Das Original bleibt erhalten. Beim bloßen Ändern einer Eigenschaft wird weiterhin die bestehende Ziel-GUID verwendet und keine neue ID vergeben.

Quellen:

- [Aktuelle Anno-117-Liste der Community-GUID-Bereiche](https://github.com/anno-mods/GuidRanges/blob/main/117/guids.md)
- [Modloader-Dokumentation: Safe Ranges und Lokalisierung](https://jakobharder.github.io/anno-mod-loader/changes-117/#safe-ranges)
