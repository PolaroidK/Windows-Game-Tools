# Bedienung

## Ein Mod-Projekt erstellen

Die Oberfläche ist standardmäßig deutsch. Kategorien, Schwierigkeitsgrade und Aktionen zeigen deutsche Bezeichnungen; die vom Spiel geforderten englischen Schlüssel werden intern gespeichert. Neue Mod-Namen, Beschreibungen und Kategorien enthalten immer deutsche Metadateneinträge. Englische Pflichtangaben bleiben als zusätzliche Einträge erhalten.

Fehlt ein eigener Assetname, wird nach einem geerbten Namen im Basis-Asset gesucht. Technische Einträge ohne Namen bekommen eine eindeutig gekennzeichnete Bezeichnung aus Vorlage und GUID. Die Spalte für den internen Namen zeigt dann ausdrücklich, dass kein solcher Name hinterlegt ist.

Eine ModID besteht im Assistenten aus ASCII-Buchstaben, Zahlen, Bindestrichen oder Unterstrichen. Ergänze möglichst deinen Erstellernamen, damit die ID eindeutig bleibt. Neue Projekte starten mit Version `1.0`. Vorhandene dreiteilige Versionsangaben fremder Mods werden ebenfalls gelesen und nicht automatisch umgeschrieben.

Der Assistent legt `modinfo.json` mit `Anno: 8` sowie `data/base/config/export/assets.xml` an. Neue Projekte enthalten zunächst keine spielwirksame Änderung. Die Eigenschaften „Sicher entfernbar“, „Neues Spiel erforderlich“, „Kampagne“ und „Mehrspieler“ sind Aussagen des Erstellers; wähle sie nach dem tatsächlichen Verhalten deiner Mod.

## ModOps und Dateien bearbeiten

Für die geführte Bearbeitung **Geführt bearbeiten** öffnen. Suche das Asset über seinen deutschen oder internen Namen und öffne es per Doppelklick oder **Eintrag öffnen**. Sein eigener Reiter zeigt die Einstellungen nach Bonusbereichen. Wähle eine Einstellung und **Wert ändern**. Der folgende Dialog zeigt den Basiswert ohne Mods und bietet bei Zahlen Halbieren und Verdoppeln an. Erst beim Übernehmen schreibt die Anwendung einen `replace`-ModOp in das Quellprojekt. Die Originaldaten werden nicht überschrieben.

Die Suche behält Text und Filter beim Wechsel zwischen Asset-Reitern. Derselbe Eintrag öffnet sich nur einmal. Das Kreuz am Reiter schließt die Ansicht. Einzelne Werte lassen sich ebenfalls per Doppelklick bearbeiten.

Der ModOp-Assistent beginnt mit **Asset und Einstellung wählen**. Danach Aktion und neuen Wert wählen. Die vorhandene Ziel-GUID, der Datenpfad und der Elementname werden übernommen; **XML-Details** erlaubt bei Bedarf manuelle Eingaben. Bestehende Assets behalten ihre Kennung. Der neue Wert wird als Text maskiert, beispielsweise wird `&` korrekt kodiert. Verschachtelte XML-Inhalte ergänzt du im Editor.

Die Vorschau zeigt die erzeugte Operation vor dem Einfügen. Kommentare in der assets.xml bleiben erhalten. Der Assistent formatiert die Datei beim Einfügen neu.

Für eine neue Variante **Neues Asset** wählen. Eine Vorlage und einen deutschen Namen angeben. **Privat verwenden** vergibt IDs automatisch aus 2.001.000.000–2.001.009.999. **Veröffentlichen** prüft deinen eigenen reservierten Block in der aktuellen Community-Liste. Eine Vorschau reserviert nichts; erst beim Speichern wird erneut auf belegte IDs geprüft. Deutsche und englische Namensdateien werden zusammen mit dem Asset gespeichert. Ohne englische Eingabe bleibt auch dort der deutsche Name erhalten. Details zu Prüfordnern und Grenzen stehen unter [GUID-Bereiche](GUID-BEREICHE.md). Baumenü- oder Händlerverknüpfungen werden anschließend ergänzt.

In den Asset-Einstellungen umbrechen lange Bezeichnungen. Horizontales Scrollen ist dort deaktiviert; vertikal wird bei vielen Einträgen gescrollt. Die XML-Ansichten behalten beide Scrollrichtungen für lange Rohdatenzeilen.

Über **Neue Datei** können weitere relative Projektpfade angelegt werden. Dateien außerhalb des Projekts und verknüpfte Dateien werden nicht bearbeitet. Der Texteditor unterstützt Dateien bis 16 MB. **Strg+S** speichert die geöffnete Datei; ein Wechsel fragt ungespeicherte Änderungen ab.

## Prüfen, paketieren und installieren

**Struktur prüfen** liest die Modinfo einschließlich JSONC-Kommentaren und nachgestellter Kommas. Die Prüfung kontrolliert erforderliche Angaben, Anno-Kennung und XML-Syntax. Ein älteres Versionsschema erscheint als Hinweis. Paketieren und Installation werden bei Strukturfehlern blockiert.

Ein ZIP enthält genau einen übergeordneten Modordner. Entpacke diesen nach `Dokumente/Anno 117 - Pax Romana/mods`. ZIPs werden außerhalb des Quellprojekts gespeichert. Entwicklungsordner wie `.git`, `.vs`, `bin` und `obj` werden ausgelassen.

**Im Spiel installieren** kopiert in einen ausgewählten Mods-Ordner. Vor der Aktualisierung einer vorhandenen Version erscheint eine Rückfrage. Die alte Version wird in einem Nachbarordner aufbewahrt:

```text
Anno 117 - Pax Romana/
├── mods/
│   └── deine-mod/
└── .anno-mod-studio/
    └── Backups/
        └── deine-mod-ZEITSTEMPEL/
```

Quellprojekt und Installationsziel müssen verschiedene Ordner sein. Beende Anno vor dem Aktualisieren. Falls das Einsetzen der vorbereiteten Kopie fehlschlägt, versucht das Programm, die bisherige Version zurückzustellen. Die Rücksicherung einzelner Sicherungsordner erfolgt derzeit manuell bei geschlossenem Spiel.

## Installierten Bestand pflegen

Die Bestandsansicht liest Modinfo-Dateien in Sammlungen bis zu vier Verzeichnisebenen. Sie berücksichtigt `active-profile.txt` oder ein Profil, auf das `profile.txt` verweist. „Aktiv laut Profil“ ist ein Profilstatus und kein Nachweis für erfolgreiches Laden. Bei fehlendem Profil zeigt die Anwendung „Profil unbekannt“. Eine per `-` im Ordnernamen deaktivierte Mod wird ebenfalls angezeigt.

Du kannst eine ausgewählte Mod als ZIP sichern, den Ordner öffnen, eine Suche bei mod.io starten oder den Bestand als JSON exportieren. Eine Projektkopie enthält die vorhandene ModID; ändere diese, wenn du einen eigenständigen Fork parallel installieren möchtest.

## Speicherorte

- Projekte: standardmäßig `Dokumente/Anno 117 Mod Studio/Projects`, in der App änderbar.
- Einstellungen: `%LOCALAPPDATA%/de.solvex.anno117modstudio/settings.json`.
- Installationssicherungen: `.anno-mod-studio/Backups` neben dem ausgewählten Mods-Ordner.
- ZIPs und Bestandsberichte: am jeweils selbst gewählten Speicherort.

## Automatische GUID- und Namenssuche

Die Standardsicht ordnet Inhalte anhand echter Komponenten, Spielvorlagen und Basis-Assets ein. Items, Gebäude, Produktionsketten, Farmmodule, Waren, Schiffe, Effekte, Aufträge und Konfigurationen bleiben auch ohne erkannte Zahlenfelder zugänglich. Nur ausdrücklich erkannte strukturelle Ablaufknoten und Editorhilfen werden ausgeblendet. Unbekannte Vorlagen bleiben sichtbar.

Verknüpfte Bonus- und Effektassets werden über ausdrücklich erkannte XML-Verweise ihrem Spieleintrag zugeordnet. Sie erscheinen in dessen Asset-Reiter statt als gleichnamige Suchtreffer. Gleiche Namen allein werden nie zusammengefasst. Zielgebäude, Produkte und Symbole werden dabei nicht als Bonusbausteine verfolgt. Eigenständige Effekte bleiben auffindbar; **Einzelne Bausteine** zeigt zusätzlich die vollständige Liste. **Nur erkannte Zahlenfelder** ist ein freiwilliger Zusatzfilter.

Im Asset-Reiter filtert die linke Bereichsliste beispielsweise nach Grundbonus, verstärktem Bonus oder mythischem Inselbonus. Die Tabelle zeigt Wert, deutsche Feldbezeichnung und Ziel-GUID. Beim Ändern eines Bonus verwendet der Patch diese Ziel-GUID, nicht automatisch die Item-GUID. **Technische Eigenschaften** blendet weitere Rohdaten ein. Die Asset-Identität selbst kann nicht über die geführte Bearbeitung verändert werden. Werden Boni von mehreren Spieleinträgen verwendet, muss die gemeinsame Änderung im Dialog ausdrücklich ausgewählt werden.

Beispiel aus der am 05.11.2026 geprüften Installation: Gabrias erscheint einmal mit acht verknüpften Bonusbausteinen. Seine Grund-Zusatzproduktion liegt auf GUID `160094`, die verstärkte Variante auf `160095`, der Nachbarschafts-Prestigebonus auf `166612` beziehungsweise `166614`. Diese Varianten werden getrennt bearbeitet.

Die Oberflächen zeigen kurze Beschriftungen. Archivquellen stehen im Tooltip des Datenstands und unter **Datenherkunft** im Asset-Reiter. Lange Tabelleninhalte haben Tooltips. Checkboxen, Textfelder und Auswahllisten verwenden eine gemeinsame Mindesthöhe und feste Ausrichtung.

Für die Namensauflösung bleiben die vollständigen Basisdaten intern verfügbar. In den Tabellen werden höchstens die ersten 500 gefilterten Treffer angezeigt; eine genauere Suche grenzt die Liste weiter ein.

Beim Start vergleicht die Anwendung Namen, Größen und Änderungszeiten der relevanten RDA-Archive mit dem gespeicherten Index. Bei Änderungen wird er automatisch neu aufgebaut. Bei unverändertem Archivstand wird der Cache geladen. **Spieldaten einlesen** erzwingt einen Neuaufbau. Der Spielordner muss den Unterordner `maindata` enthalten.

Die Suche liest `data/base/config/export/assets.xml`, `data/base/config/export/templates.xml` und `data/base/config/gui/texts_german.xml` direkt aus RDA-2.2-Archiven. Höher nummerierte `zz_patchfiles_*.rda` werden zuerst geprüft; fehlende Dateien werden aus `config.rda` gelesen. Am 05.11.2026 wurden nach Update 3 insgesamt 42.359 Assets aus neun berücksichtigten Archiven indiziert. Die Standardsicht enthält 27.522 Einträge; 12.651 technische Hilfsbausteine sind ausgeblendet und 2.186 Bonusbausteine ihren Spieleinträgen zugeordnet. Die Zahlen hängen von der Installation ab. Der vollständige Index bleibt für Namen und Verknüpfungen lokal verfügbar.

Spielnamen werden über `Text/OasisId` mit den deutschen `LineID`-Texten verknüpft. Die Namens- und Template-Suche berücksichtigt dabei Basis-Assets. Technische interne Bezeichner ohne Spieltext werden über ein deutsches Glossar erklärt; unbekannte Begriffe bleiben Originalbezeichner. Die Herkunft wird am ausgewählten Treffer angezeigt. Es handelt sich bei diesen technischen Bezeichnungen nicht um offizielle Übersetzungen des Spiels.

Die Eigenschaftsliste zeigt direkt im gewählten Asset und seinen erkannten Bonusbausteinen definierte Werte. Template-Standardwerte, vollständige Eigenschaftsvererbung, unbekannte Verweistypen und bereits angewandte Mods werden nicht simuliert. Die Einordnung als Spielinhalt ist daher keine Garantie für eine vollständig geführte Bearbeitung. Bei anderen Mods, die denselben Wert ändern, muss die Ladereihenfolge in den Mod-Abhängigkeiten beachtet werden. Die Spielarchive selbst bleiben unverändert; Änderungen werden über Mods angewendet.

Originale Spielordner und installierte Modordner können nicht direkt als Arbeitsprojekt geöffnet werden. Nutze **Als Projektkopie bearbeiten** und einen getrennten Quellprojektordner. Die Installation akzeptiert nur einen Ordner mit dem Namen `mods` und sichert eine vorhandene Modversion vor einer Aktualisierung.

Der lokale Index liegt unter `%LOCALAPPDATA%/de.solvex.anno117modstudio/GameData`. Die extrahierten Spieldateien bleiben dort und gehören weder in das Quellcode-Repository noch in ein Mod-ZIP.

Die Anwendung meldet keine Nutzungsdaten an einen Server. Im Modus **Veröffentlichen** lädt sie die öffentliche GUID-Bereichsliste direkt von GitHub; dein eingegebener Moddername wird lokal mit der Liste verglichen. Beim Speichern wird die Reservierung erneut online geprüft. Der Privatmodus benötigt dafür keine Verbindung. Die Schaltflächen für Modding-Doku, Bereichsreservierung und Modsuche öffnen den Standardbrowser. Ein Verweis auf das private Projekt-Repository ist nicht in der App enthalten. Die App lädt Mods nicht automatisch herunter und bestätigt keine Kompatibilität mit einem bestimmten Spielpatch.
