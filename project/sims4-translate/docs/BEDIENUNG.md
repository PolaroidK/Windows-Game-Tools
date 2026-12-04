# Sims4-Translate verwenden

## Eine Übersetzung anlegen

Über **Package öffnen** wird ein Sims-4-Package gewählt. Anschließend lässt sich eine deutsche STBL-Arbeitskopie anlegen oder das Original bearbeiten. Die Arbeitskopie enthält deutsche Textressourcen; andere Modressourcen bleiben im Original. Bereits vorhandene Arbeitskopien werden zum Fortsetzen geöffnet. Im normalen Mods-Ordner richtet die Anwendung für eine dort gespeicherte Arbeitskopie die Übersetzungspriorität in `Resource.cfg` ein.

Die Tabelle bevorzugt deutsche STBLs. Bei vorhandenen englischen Tabellen werden Original und Deutsch über Ressourceninstanz und String-Key zugeordnet. Bei einer getrennten Arbeitskopie sucht die Anwendung beim Öffnen nach dem passenden Original im Mods-Bestand. Kann sie es nicht finden, bleibt der gespeicherte Text sichtbar; fehlende Originaltexte werden nicht erfunden.

Über **Datei → CSV importieren** öffnet sich eine Textliste als eigenes Projekt. Unterstützte Originalspalten heißen `source`, `english`, `en`, `original` oder `text`; Übersetzungen können `german`, `de`, `target` oder `translation` heißen. IDs und Prüfstatus bleiben beim CSV-Export erhalten.

## Bearbeiten und prüfen

- Die Deutsch-Spalte lässt sich direkt bearbeiten. Für lange Texte dienen die beiden Felder unterhalb der Tabelle; **Übernehmen** bestätigt die Änderung.
- Suche, Status und STBL-Instanz schränken die Anzeige ein. Originaltexte bleiben unverändert.
- **Übersetzung** enthält Wörterbuch, Offline-Glättung, Pronomen- und Wicked-Begriffskorrekturen sowie Suchen/Ersetzen und Rückgängig.
- Rot bedeutet fehlend, Blau prüfen, Gelb teilweise und Grün validiert. Die Beschriftung nennt den Status zusätzlich zur Farbe.
- **Auswahl validieren** bestätigt ausgefüllte Texte und lernt geeignete Wörter ins persönliche Wörterbuch beziehungsweise vollständige Texte in den getrennten Modtext-Speicher. Eine spätere Bearbeitung hebt die Validierung auf.
- Nur Wörter und feste Begriffe zählen zum Wörterbuch. Dialoge, Menütexte und ganze Sätze gehören in **Modtexte**; technische Ressourcenkennungen und reine Layoutreste werden ausgesondert.

## Wörterbuch ohne Dubletten

Das mitgelieferte `Deutsch_Master.dct` wird nur angelegt, wenn noch kein persönliches Wörterbuch vorhanden ist. Ein vorhandenes Wörterbuch wird beim Programmstart nicht ersetzt.

Beim Lernen, Import-Zusammenführen und Speichern wird nach dem **normalisierten Ausgangsbegriff** zusammengeführt. Groß-/Kleinschreibung einschließlich `ß`/`SS`, typografische Anführungszeichen, mehrfacher Leerraum und Layout-Zeilenumbrüche erzeugen keinen zweiten Eintrag. Verschiedene IDs allein erzeugen ebenfalls keinen zweiten Eintrag. Bei konkurrierenden Übersetzungen wird eine echte deutsche Übersetzung gegenüber einer bloßen Kopie des Ausgangstextes bevorzugt; bei gleicher Eignung gilt der zuletzt übernommene Eintrag.

**Wörterbuch → DCT-/CSV-Wörterbücher laden** ergänzt den Arbeitsspeicher. **Geprüfte Begriffe lernen** aktualisiert das persönliche Wörterbuch; **Wörterbuch speichern** exportiert den zusammengeführten Bestand. **Begriffe exportieren** exportiert nur geeignete Begriffe der geöffneten Datei. DCT-Dateien unterstützen den DCT-2-Kopf und reine Zlib-Nutzdaten. CSV-Dateien unterstützen Semikolon, Tabulator oder Komma, UTF-8-BOM, Zitate und mehrzeilige Felder.

Der mitgelieferte Bestand enthält 6.365 Wörter und feste Begriffe. **Wörterbuch anzeigen** bietet eine Suche nach englischen und deutschen Begriffen. Beim Öffnen eines älteren gemischten Wörterbuchs werden ganze Modtexte gesondert abgelegt, bevor das Wörterbuch auf Wörter reduziert wird. Vor einer Änderung des persönlichen Wörterbuchs wird es gesichert. Eigene abweichende Übersetzungen werden durch bekannte Inhaltskorrekturen nicht pauschal überschrieben.

Die Wörterbuchhilfe kann einzelne Wörter und feste Begriffe innerhalb einer Beschreibung ergänzen. Längere feste Begriffe haben Vorrang vor ihren Einzelwörtern. Das Ergebnis bleibt ausdrücklich **Teilweise**, auch wenn viele Wörter erkannt wurden: Satzbau, Beugung und Zusammenhang musst du selbst zu gutem Deutsch überarbeiten und danach validieren. Platzhalter, Format-Tags, Dateinamen, URLs und unterstützte Modnamen bleiben erhalten. Technische Ressourcenkennungen werden dafür nicht in vermeintliche Wörter zerlegt.

## Eigener Bereich für Modtexte

**Modtexte** zeigt den eigenen Speicher mit Original, deutschem Text und Prüfstatus. Suche und Filter helfen beim Verwalten eigener Einträge. Der mitgelieferte Bestand enthält 6.622 geprüfte Modtexte. Sie zählen nicht als Wörterbucheinträge.

Nur freigegebene Texte werden bei einem Treffer des vollständigen Ausgangstextes übernommen. Ein Treffer innerhalb eines längeren Satzes genügt nicht. Tags, Platzhalter und referenzierte Dateinamen müssen passen. Nach dem Bearbeiten eines Modtexts erlischt seine Freigabe. **Auswahl freigeben** verlangt die bewusste Inhaltsprüfung; ungeprüfte oder leere Texte bleiben gesperrt. **Freigabe aufheben**, **Auswahl entfernen** und **Speichern** verwalten den Bestand.

Der persönliche Speicher heißt `mod_texts.json` im Benutzerprofil. Änderungen werden atomar gespeichert und vorhandene Dateien vorher gesichert. Ein vorhandener persönlicher Bestand wird nicht durch einen neuen mitgelieferten Bestand ersetzt. Importierte vollständige Texte bleiben zunächst ungeprüft.

## Speichern und fortsetzen

**Speichern** schreibt die aktuell geöffnete Datei. Existiert das Ziel, wird vorher eine `.bak`-Sicherung angelegt. **Speichern als** erhält die Quelldatei. **STBL-Übersetzung exportieren** schreibt nur die bevorzugten deutschen Textressourcen. Die Ausgabe wird zunächst vollständig aufgebaut und geprüft und dann atomar ersetzt. Ungültige String-Zuordnungen führen zum Abbruch des Speicherns.

Beim Speichern werden Prüfstatus und letzte Arbeit im Benutzerprofil festgehalten. **Datei → Unfertige Arbeit fortsetzen** zeigt bis zu 20 zuletzt verwendete vorhandene Dateien mit offenen oder zu prüfenden Texten. Der Speicherort ist `%LOCALAPPDATA%\de.solvex.sims4translate`. Das bis Version 1.0 genutzte Profil `%LOCALAPPDATA%\Sims4Uebersetzer` wird beim ersten Start vollständig dorthin verschoben, damit vorhandene Wörterbücher, `settings.ini`, `package_state.json` und `recent_work.json` weiter nutzbar sind. Beschädigte Prüfstandsdateien werden gemeldet und nicht still überschrieben.

## Optionale Online-Funktionen

Ohne Online-Einrichtung funktionieren Öffnen, Bearbeiten, Wörterbuch, Offline-Korrekturen, Prüfung und Speichern.

In **Einstellungen** stehen Google oder Groq KI zur Auswahl. Groq benötigt einen eigenen API-Schlüssel und ein verfügbares Modell. Voreingestellt ist `llama-3.1-8b-instant`; das Modell lässt sich ändern. Der Schlüssel liegt ausschließlich in der persönlichen `settings.ini`, alternativ wird `GROQ_API_KEY` gelesen. Er gehört weder in Git noch in eine Auslieferung. Die Dienstverfügbarkeit und Limits richten sich nach dem jeweiligen Anbieter.

Vor einem Online-Auftrag zeigt die Anwendung Dienst und Zeilenzahl und verlangt die Bestätigung zum Senden dieser Texte. Validierte Zeilen werden ausgelassen. Platzhalter, Tags und Format-Tokens müssen in der Antwort unverändert und gleich oft enthalten sein. Groq-Antworten müssen außerdem jede angeforderte ID genau einmal liefern. Fehlerhafte oder abgebrochene Aufträge in der geöffneten Datei übernehmen keine Teilergebnisse. Nach erfolgreicher Übernahme sind Prüfen und Speichern weiterhin erforderlich.

**Mods → Übersetzungsordner mit Groq lektorieren** verarbeitet mehrere Arbeitskopien. Jede Datei wird erst nach vollständiger Antwortprüfung gespeichert und vorher gesichert. Bei einem Abbruch bleiben bereits vollständig gespeicherte Dateien erhalten; die gerade unvollständige Datei wird nicht geschrieben. Der Abschlussbericht liegt unter dem Benutzerprofil in `reports`, nicht neben der Setup-EXE.

## Mods prüfen und ordnen

Die Mods-Prüfung liest Packages, bewertet offene Texte und englische Pronomen und zeigt auffällige Dateien. Fehlerhafte Packages werden einzeln benannt. Der CSV-Bericht liegt als `last_package_audit.csv` im Benutzerprofil. Eine Prüfung allein schreibt keine Moddateien.

Die Sortierung zeigt zuerst einen Plan. Übersetzungen kommen in `a_Uebersetzung`, Originalmods und `.ts4script`-Dateien in passende Modordner. Unbekannte Dateitypen bleiben stehen. Bereits belegte Ziele werden als Konflikte ausgelassen. Verknüpfte Dateien/Ordner werden nicht verschoben; alle Pfade müssen innerhalb des gewählten Ordners bleiben. Bei einem Fehler werden bereits ausgeführte Verschiebungen zurückgenommen; eine unvollständige Rücknahme wird ausdrücklich gemeldet. Vor einer Änderung an `Resource.cfg` wird diese gesichert. Eigene Ladeeinträge bleiben erhalten.

## Grenzen und Fehlerhilfe

- DBPF-Packages und STBL-Version 5 werden unterstützt. Ressourcen können unkomprimiert, Zlib-komprimiert oder im übernommenen internen Format vorliegen. Andere Kompressionsarten werden beim Lesen betroffener Textressourcen gemeldet.
- Bei beschädigten STBLs nennt die Oberfläche die Anzahl übersprungener Tabellen. Ein vollständiges Speichern erhält unveränderte Ressourcen; ein STBL-Export enthält bewusst ausschließlich Textressourcen.
- Speicherfehler: Pfad und Schreibrechte prüfen, Sicherung erhalten und die Fehlermeldung beachten. Ein erfolgreicher Package-Schreibvorgang kann bereits erfolgt sein, wenn erst das anschließende Speichern des Prüfstands scheitert; die Oberfläche meldet dann den nicht abgeschlossenen Gesamtvorgang.
- Online-Ergebnisse und sprachliche Heuristiken ersetzen keine inhaltliche Prüfung. Den fertigen Mod zusätzlich im Spiel ausprobieren.

Tastenkürzel: `Strg+O` öffnen, `Strg+S` speichern, `Strg+Umschalt+S` speichern als, `Strg+Z` rückgängig, `Strg+R` suchen/ersetzen, `F5` Wörterbuch, `F9` Auswahl online übersetzen, `F1` Auswahl validieren.
