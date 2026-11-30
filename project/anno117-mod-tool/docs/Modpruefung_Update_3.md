# Prüfung der installierten Mods für Update 3.0

Prüfstand: **5. November 2026, nach dem Rollout**. Dieser Bericht ersetzt den Vorab-Abgleich vom selben Morgen.

Die installierte Steam-Fassung meldet Build **26043928** und einen abgeschlossenen Installationszustand. `config.rda` und `zz_patchfiles_300.rda` wurden am 05.11.2026 aktualisiert. Der neu aufgebaute Index umfasst **42.359 Assets**, zuvor 33.040. Die [offiziellen Patchnotes](https://www.anno-union.com/de/updates/anno-117-pax-romana-patch-3-0/) nennen den Rollout am 05.11.2026 um 11:00 Uhr.

## Ergebnis

**18 Mods wurden einzeln gegen die XML-Bestände vor und nach Update 3 geprüft.** Dabei kamen keine neuen nicht gefundenen Patchziele hinzu. Sechs Mods erzeugen allerdings insgesamt **17 solche Warnungen**, die bereits im vorherigen Datenstand bestanden. Zusätzlich wurde eine konkrete Wechselwirkung zwischen Faster Warehouses und Warehouses provide Storage offline nachvollzogen.

Die installierten Mod-Dateien wurden nicht bearbeitet; ein SHA-256-Abgleich vor und nach der Einzelprüfung bestätigte unveränderte Dateien. Der vorhandene `mods/mod-loader.log` ist weiterhin vom **09.05.2026, 22:36 Uhr**. Er ist kein aktuelles Update-3-Protokoll. Ein Spieltest und Freigaben der jeweiligen Mod-Ersteller sind durch diese Offline-Prüfung nicht ersetzt.

| Mod | Lokale Version | Tatsächlicher XML-Eingriff | Nicht gefundene Ziele vorher → Update 3 |
|---|---|---|---|
| Double-Production | 1.1.0 | Setzt Produktionsausgabe auf **2** und internen Ausgabespeicher auf 10 für ausgewählte Produktionsvorlagen. Das ist ein fester Wert, keine allgemeine Multiplikation. | 0 → 0 |
| hotoki-aqueductboost | 1.0.0 | Wasserversorgung 10.000; Radius 250, Straßenreichweite 500; versucht außerdem Wasserverbrauch 1 zu setzen. | **2 → 2** |
| hotoki-fasterWarehouses | 1.0.0 | Verladegeschwindigkeit 2,0; parallele Verladeplätze je ausgewählter Stufe 3 beziehungsweise 5. | **9 → 9** |
| hotoki-nofertilities | 1.0.1 | Entfernt Fruchtbarkeits- und Vorkommensanforderungen aus Factory7-Daten. | **1 → 1** |
| hotoki-rebalancedFarms | 1.0.0 | Setzt konkrete Feld- und Weidelimits römischer und keltischer Betriebe, unter anderem auf 40 Felder. | **2 → 2** |
| LB_Projet_Woodcutter_Trees_x40 | 1.0.0 | Setzt `FreeAreaProductivity/NeededArea` bei sechs Waldproduktionen auf **40**. Der Dateiname bedeutet keinen Faktor ×40. | 0 → 0 |
| Marsh-radius | 1.0.0 | Setzt Sumpfkanal-Ausbreitung in der Bewässerungskonfiguration auf mindestens und höchstens 999; bewässert auch das Kanalfeld. | 0 → 0 |
| ship-speed | 1.2.0 | Ändert Grundgeschwindigkeiten ausgewählter Schiffe, unter anderem auf 8,04 bis 8,6. | 0 → 0 |
| Smaller Dirty Industry (CheapOrange) | 1.7 | Setzt den Effektradius ausgewählter schmutziger Industrien und Bergproduktionen auf 15. | 0 → 0 |
| traiding-trader | 1.1.0 | Setzt mehrere Händler-Sortimentskosten auf **−1000** und die Kostensteigerung auf 0. | 0 → 0 |
| Amphitheatre provides all Public Services (Taludas) | 1.0.1 | Ändert öffentliche Dienste und Effekte des Amphitheaters. | **1 → 1** |
| Cheaper & Faster Streets | 1.0.0 | Ändert Straßen- und Brückenkosten sowie Geschwindigkeitsfaktoren, teilweise über berechnete ModValues. | **2 → 2** |
| Public Building Effects Island Wide (Taludas) | 1.0.2 | Reichweiten öffentlicher Gebäude auf 9999; Aquädukt-Dienste über inselweite Effekte. | 0 → 0 |
| Specialist Effects from Villa and Officium Island Wide (Taludas) | 1.1.0 | Ändert Spezialisten- und Gebäudeeffekte auf inselweite Wirkung; optionaler Zweig für Harbour Officium. | 0 → 0 |
| Warehouses provide Storage (Taludas) | 1.0.0 | Ergänzt Lagerkapazität abhängig von Verladeplätzen und Option `$storage`; Standardwert **5**. | 0 → 0 |
| Nostalgic Items Extended | 1.2.0 | Ergänzt Spezialisten, Boni, Belohnungspools und optionale Kompatibilitätszweige. Modinfo verlangt ein neues Spiel. | 0 → 0 |
| More Ship slots | 1.0.0 | Itemcontainer der drei angegebenen Schiffe auf 11 Plätze; Modifikationsgrenzen auf 3, 5 und 7. | 0 → 0 |
| Pleasure Ship | 1.1.0 | Ergänzt ein Schiff auf Basis einer Quinquereme, mit eigener GUID, 10 Plätzen, 6000 Grundtrefferpunkten, Baukosten und zugehörigen Boni. | 0 → 0 |

Ein Ergebnis ohne Warnung bestätigt nur die geprüften XML-Operationen, nicht sämtliche Effekte im Spiel oder vollständige Abdeckung neuer ägyptischer Inhalte. Feste GUID-Listen erweitern sich durch ein Spielupdate nicht automatisch.

## Konkrete Befunde

- **Aqueduct Boost:** `/Values/AqueductDistributor/WaterConsumption` fehlt bei GUID 19753 und 29526 in beiden Datenständen. Andere Operationen der Mod haben passende Ziele.
- **Faster Warehouses:** Neun Warnungen betreffen `LogisticNode/QueueConfiguration`, `LoadingSpeed` oder `ProcessingQueueParallelCount` bei den angegebenen GUIDs 3402, 3403, 3406, 7037, 7038 und 7039. Weitere angegebene Lager-/Hafenziele werden gefunden.
- **No Fertilities:** Der allgemeine Pfad `//Asset/Values/Factory7/NeededDeposit` findet in beiden Datenständen keinen Knoten. Das Entfernen bereits fehlender Daten ist von einem falsch ausgeführten Ersatz zu unterscheiden.
- **Rebalanced Farms:** `ModuleOwner/ModuleLimits/Main` fehlt bei GUID 31750 und 31764. Die Mod kommentiert diese Stellen selbst als nicht funktionierend.
- **Amphitheatre:** `Building/FunctionalEffects` fehlt beim angegebenen Ziel GUID 3621. Die neue Fassung besitzt dort unter anderem einen `PublicServiceEffect`; eine Anpassung braucht eine gezielte Überprüfung der gewünschten Dienste.
- **Cheaper & Faster Streets:** `Cost/ItemsPerCost` fehlt bei GUID 28602 und 77927. Zusätzlich steht hinter `</ModOps>` unzulässiger Klartext. Ein strikter XML-Parser lehnt diese Datei ab; das verwendete Patchwerkzeug toleriert den Nachlauf. Beides bestand bereits vor Update 3.

### Nachgewiesene Wechselwirkung der Lagermods

Warehouses provide Storage erkennt zusätzliche Ausbaustufen anhand der Zahl paralleler Verladeplätze **4** beziehungsweise **6**. Faster Warehouses verändert bestimmte Ziele zuvor auf **3** beziehungsweise **5**. Dadurch trifft die Bedingung für die mittlere Ausbaustufe nicht mehr zu.

In einer gezielten Offline-Sequenz wurde zuerst Faster Warehouses auf die aktuellen Spieldaten angewendet und dessen XML-Ergebnis anschließend mit Warehouses provide Storage gepatcht. Option `$storage` blieb auf dem Standardwert 5:

| GUIDs | Nur Storage-Mod: `StorageMax` | Faster Warehouses, danach Storage-Mod: `StorageMax` |
|---|---:|---:|
| 3310, 7055 | 5 | 5 |
| **3311, 7056** | **10** | **5** |
| 3312, 7057 | 20 | 20 |

Diese Zahlen beziehen sich auf das geprüfte Feld `Warehouse/WarehouseStorage/StorageMax`, nicht auf die gesamte Inselkapazität. **Die mittlere Stufe verliert in dieser Kombination einen Teil des vorgesehenen Zusatzlagers.** Das ist ein Befund der Offline-Sequenz und bleibt im Spiel zu kontrollieren. Eine Reparatur sollte als getrennte Projektkopie vorbereitet werden und auf stabilen Stufenmerkmalen statt auf den veränderbaren Verladeplätzen beruhen. Die installierten Dateien wurden dafür nicht verändert.

## Methode und Grenzen

Verwendet wurde `external/xmltest2.exe` aus den [Anno Modding Tools](https://github.com/anno-mods/vscode-anno/tree/6561b1b0fef1c6d765430db31400332d8977ed69), Stand `6561b1b0fef1c6d765430db31400332d8977ed69`, geprüfter Git-Blob `3226073500324382fb99cafcd77a3648196d5818`. Das Werkzeug verarbeitet die hier verwendeten kurzen Anno-117-ModOps und ModValues. Seine Ausgabe ist kein Nachweis, dass es binär dem Modloader des installierten Updates entspricht.

Die Einzelprüfung verwendete denselben Modbestand einmal mit dem vorherigen und einmal mit dem aktuellen `assets.xml`. Für die kontextbezogene Prüfung wurden **Kopien unter build/anno117-mod-tool/** verwendet: numerische Mod-Options-Standardwerte und die im lokalen Profil vorhandenen optionalen Mod-Bedingungen wurden darin aufgelöst. Nicht installierte optionale Partner wurden nicht als vorhanden vorgetäuscht. Unaufgelöste Variablen blieben dabei keine übrig. Es wurden Warnungs- und Fehlerzeilen ausgewertet; allein Exitcode 0 wäre kein ausreichendes Ergebnis.

Die Einzeltests simulieren keine vollständige gemeinsame Ladefolge aller 18 Mods. Die Lagermod-Sequenz prüft genau die oben beschriebene Kombination. Originale Spieldaten, Spielstände, Mod-Aktivierungen und installierte Mod-Dateien blieben unverändert.

Für einen abschließenden Update-3-Nachweis fehlen ein frisches `mod-loader.log`, die Prüfung betroffener Funktionen im Spiel und gegebenenfalls aktuelle Freigaben der Mod-Ersteller. [Modloader-Diagnose](https://jakobharder.github.io/anno-mod-loader/debug/)
