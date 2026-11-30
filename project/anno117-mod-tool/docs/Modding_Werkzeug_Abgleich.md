# Abgleich mit Modding-Werkzeugen

Stand: 5. November 2026. Die Prioritäten ergeben sich aus dem lokalen Modbestand und den Dokumentationen der Modding-Werkzeuge. Die Einschätzung der Priorität ist eine Projektentscheidung.

| Bereich | Stand im Mod Studio 1.0 | Bedeutung im vorhandenen Bestand |
|---|---|---|
| Aktuelle Spieldaten und deutsche Namen | Automatischer Archivabgleich, lokale Assets, deutsche Texte und Spielvorlagen | Update 3 erweitert den geprüften Bestand von 33.040 auf 42.359 Assets. |
| Inhalt und Bonus unterscheiden | Asset-Reiter mit explizit verknüpften Boni und tatsächlicher Ziel-GUID | Spezialisten bestehen aus Item, Grundbonus, verstärktem Bonus und weiteren Effekten. |
| Spielarchive schützen | Nur lesender Zugriff; Änderungen als ModOps in getrennten Projekten | Fremde Mods werden als Projektkopie bearbeitet. |
| Patchprüfung und Vorher/Nachher | XML-/Metadatenprüfung vorhanden; externe Offline-Prüfung für die Bestandsanalyse durchgeführt | Die App besitzt noch keine vollständige Modloader-Simulation. Ein integrierter Patchvergleich hat hohe Priorität. |
| Mod-Abhängigkeiten und Ladereihenfolge | Metadaten im Editor zugänglich; vollständiger Abhängigkeitsgraph noch offen | Mehrere Taludas-Mods verwenden die späte Ladephase; Nostalgic Items enthält optionale Kompatibilitätszweige. |
| Mod-Optionen | Im Texteditor bearbeitbar; geführter Optionseditor noch offen | Warehouses provide Storage verwendet `$storage`, Standardwert 5. |
| Effektive Werte mit anderen Mods | Noch offen | Mehrere Mods können dieselben Eigenschaften oder Selektionsbedingungen beeinflussen. |
| Geerbte Eigenschaftswerte | Einordnung und Namen berücksichtigen Basis-Assets; vollständige Wertauflösung noch offen | Eine geerbte Einstellung darf nicht versehentlich am gemeinsamen Basis-Asset verändert werden. |
| Eigene Assets und Übersetzungen | Geführte Ableitung mit automatischer GUID-Vergabe, Kollisionsprüfung und deutschen/englischen Namensdateien; Baumenü- und Händlerzuordnung noch manuell | Pleasure Ship und Nostalgic Items ergänzen eigene Assets und Texte. |
| Diagnoseprotokoll | Extern geprüft; integrierte Logauswertung noch offen | Das vorhandene mod-loader.log ist vom 09.05.2026 und belegt keinen Start unter Update 3. |
| Grafik und Modelle | Textdateien können bearbeitet werden; kein Modell- oder Texturkonverter | Die vorhandenen Inhaltsmods referenzieren CFG-, Bild- und andere Spieldateien. |

Die Anno Modding Tools dokumentieren GUID-Navigation einschließlich eigener Mod-Assets, Patchanalyse und den Vergleich von Original- und Patchdaten. Daraus ergibt sich für dieses Projekt als nächster größerer Schritt die integrierte Patchprüfung mit nachvollziehbarem Vorher/Nachher-Ergebnis. [Dokumentation der Anno Modding Tools](https://anno-mods.github.io/vscode-anno/editing/analysis/)

Die Modloader-Dokumentation beschreibt Mod-Optionen in `active-options.jsonc` und Standardwerte in der Modinfo. Ein künftiger Optionseditor sollte diese Mechanik verwenden, damit Einstellungen nicht durch das Bearbeiten installierter Mod-Dateien verloren gehen. [Modloader-Optionen](https://jakobharder.github.io/anno-mod-loader/options/)

Ladereihenfolge und Kompatibilitätszweige müssen vor einer gemeinsamen Simulation ausgewertet werden; eine alphabetische Sortierung reicht dafür nicht. [Ladereihenfolge](https://jakobharder.github.io/anno-mod-loader/loading-order/), [Gruppen und Bedingungen](https://jakobharder.github.io/anno-mod-loader/modops/control/)
