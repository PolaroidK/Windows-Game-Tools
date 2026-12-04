<p align="center"><img src="project/assets/header.png" alt="Windows-Game-Tools mit den Logos von Anno 117 Mod Studio, AoE4-Cheats und Sims4-Translate" width="100%"></p>

# Windows-Game-Tools

Drei Windows-Werkzeuge für Spieler und Modder: Anno 117 Mod Studio erstellt und pflegt Mods, AoE4-Cheats erleichtert die Cheat-Eingabe und Sims4-Translate hilft beim Übersetzen und Prüfen von Modtexten. Die Programme sind eigenständig und benötigen einander nicht; Entwickler finden ihre Quellen und Prüfwege in den jeweiligen Bereichen.

![Windows x64](https://img.shields.io/badge/Plattform-Windows%20x64-0078D6) ![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white) ![C#](https://img.shields.io/badge/Sprache-C%23-512BD4)

> **Stand:** Alle drei Produkte sind in Version 1.1 auf GitHub veröffentlicht. Brieftaube holt die Installer aus den GitHub-Releases in die Releases-Ablage; der direkte Download aus diesem privaten Repository erfordert eine berechtigte GitHub-Anmeldung.

## Bereiche auf einen Blick

| Produkt | Zweck und Zielgruppe | Stand und Zugang |
| --- | --- | --- |
| [Anno 117 Mod Studio](project/anno117-mod-tool/UEBERBLICK.md) | Mod-Projekte für Anno 117 erstellen und bearbeiten; für Spieler und Modder | 1.1 · veröffentlicht |
| [AoE4-Cheats](project/aoe-iv/UEBERBLICK.md) | Cheats in Age of Empires IV über Tastenkürzel eingeben; für Spieler | 1.1 · veröffentlicht |
| [Sims4-Translate](project/sims4-translate/UEBERBLICK.md) | Sims-4-Modtexte übersetzen und prüfen; für Übersetzer und Modder | 1.1 · veröffentlicht |

Das Kopfbild entsteht mit `npm ci --prefix project/tools/kopfbild` und `node project/tools/kopfbild/render-header.mjs` aus `project/assets/header.svg` und den Produktlogos. Die folgenden Vorschauen zeigen echte Programmoberflächen mit synthetischen Beispieldaten. Die Produktübersichten enthalten detaillierte Bedienung und weitere Anleitungen.

## Anno 117 Mod Studio

![Anno 117 Mod Studio mit einem synthetischen Hafenprojekt](project/anno117-mod-tool/docs/screenshots/mod-editor.png)

Das Werkzeug erstellt Mod-Projekte, sucht Spielassets und erzeugt XML-ModOps. Es kann bestehende Mods als Projektkopie bearbeiten, prüfen, paketieren und im Spiel installieren; die Spielarchive werden nur gelesen. Eine Strukturprüfung garantiert keine Funktion im Spiel.

**Voraussetzungen:** Windows x64 und für eigene Mods eine Anno-117-Installation. Die .NET-Laufzeit ist im Installationspaket enthalten. **Zugang und Installation:** [Release 1.1 herunterladen](https://github.com/PolaroidK/Windows-Game-Tools/releases/tag/anno117-mod-tool/v1.1). Das MSI installieren (Administratorrechte, nach `%ProgramFiles%\Solvex`) und über das Startmenü öffnen. **Erste Schritte:** Mod-Projekt erstellen, Asset auswählen, Änderung speichern und vor dem Installieren Struktur und Verhalten im Spiel prüfen. [Produktüberblick](project/anno117-mod-tool/UEBERBLICK.md) · [Bedienung](project/anno117-mod-tool/docs/BEDIENUNG.md)

## AoE4-Cheats

![AoE4-Cheats mit synthetischer Standardbelegung](project/aoe-iv/docs/screenshots/aoe4-cheats-hauptfenster.png)

AoE4-Cheats sendet 17 vorbelegte Cheats per Tastenkombination über den Spielchat. Belegungen und ein Overlay lassen sich anpassen; das Programm läuft im Infobereich und nutzt die Zwischenablage nicht.

**Voraussetzungen:** Windows x64, Age of Empires IV und eine Partie mit aktivierten Cheats; die Laufzeit ist enthalten und die Installation benötigt Administratorrechte. **Zugang und Installation:** [Release 1.1 herunterladen](https://github.com/PolaroidK/Windows-Game-Tools/releases/tag/aoe-iv/v1.1). Das MSI installieren (nach `%ProgramFiles%\Solvex`). Nach Installation das Programm im Infobereich öffnen. **Erste Schritte:** Spiel in den Vordergrund holen und eine vorbelegte Kombination verwenden; die Übersicht zeigt die Belegung. [Produktüberblick](project/aoe-iv/UEBERBLICK.md) · [Bedienung](project/aoe-iv/docs/BEDIENUNG.md)

## Sims4-Translate

![Sims4-Translate mit einem synthetischen Beispielprojekt](project/sims4-translate/docs/screenshots/sims4-translate-beispielprojekt.png)

Sims4-Translate bearbeitet Package- und STBL-Texte, unterstützt Wörterbücher, Prüfstände und Platzhalter. Google und Groq sind optionale Online-Hilfen; Texte werden erst nach Bestätigung gesendet.

**Voraussetzungen:** Windows 11 oder Windows 10 22H2 mit x64; die Laufzeit ist im Installationspaket enthalten. **Zugang und Installation:** [Release 1.1 herunterladen](https://github.com/PolaroidK/Windows-Game-Tools/releases/tag/sims4-translate/v1.1). Das MSI installieren (Administratorrechte, nach `%ProgramFiles%\Solvex`) und das Programm über das Startmenü öffnen. **Erste Schritte:** Package öffnen, eine deutsche STBL-Arbeitskopie anlegen, Übersetzung prüfen und speichern. [Produktüberblick](project/sims4-translate/UEBERBLICK.md) · [Bedienung](project/sims4-translate/docs/BEDIENUNG.md)

## Entwicklung und Prüfung

Die Produkte werden unabhängig versioniert; jeder Bereich hat eigene Quellen, Tests und ein eigenes WiX-Projekt für sein MSI. Alle drei installieren als Hersteller Solvex nach `%ProgramFiles%\Solvex\<Produkt>` und entfernen beim Installieren eine Installation mit dem früheren Setup still; persönliche Daten bleiben erhalten. Gemeinsame Werkzeuge liegen unter `project/tools/`, temporäre Ausgaben unter `build/<bereich>/`. Für Builds werden Windows x64, das jeweils angegebene .NET-10-SDK und PowerShell 7 benötigt; das WiX-Toolset kommt über NuGet. Die Bereichsanleitungen nennen genaue Versionen und Prüfungen.

Aus dem Repository-Stamm:

```powershell
# Teststufen 1 bis 3 je Bereich (Baustein dotnet-tests); Stufe 4 mit Installer-Abnahme läuft im Release-Weg.
pwsh project/tools/dotnet-tests/Test-Stufen.ps1 -Bereich anno117-mod-tool -Stufe 3 -Alle
pwsh project/tools/dotnet-tests/Test-Stufen.ps1 -Bereich aoe-iv -Stufe 3 -Alle
pwsh project/tools/dotnet-tests/Test-Stufen.ps1 -Bereich sims4-translate -Stufe 3 -Alle
python -B project/tools/check_repository.py
```

[Gemeinsame Entwicklung](project/docs/ENTWICKLUNG.md) · [Anno: Entwicklung und Prüfung](project/anno117-mod-tool/docs/ENTWICKLUNG.md) · [AoE: Entwicklung und Build](project/aoe-iv/docs/ENTWICKLUNG.md) · [Sims: Entwicklung und Prüfung](project/sims4-translate/docs/ENTWICKLUNG.md)

Ein normaler lokaler Build veröffentlicht nichts und legt nichts unter `Dokumente/Releases` ab. Die vorgesehenen Bereichstags folgen `<bereich>/v<Produktversion>`; weitere Veröffentlichungen benötigen einen entsprechenden Auftrag.

## GitHub-Releases

Jeder Bereich hat einen Prüfweg `<bereich>-check.yml` (bei jedem Push und Pull Request mit Änderungen im Bereich) und einen Release-Weg `<bereich>-release.yml`; `repository-check.yml` führt bei jedem Push die Stammprüfung und die Tests der gemeinsamen Werkzeuge aus. Ein Tag-Push veröffentlicht nichts: Der Release-Weg wird manuell auf dem Bereichstag gestartet, prüft Tag, Versionsstelle und `docs/RELEASE_NOTES.md`, führt den Prüfweg aus, führt Stufe 4 mit Abnahme-Tests aus, baut das MSI, prüft Installation, Update und Deinstallation mit der Installer-Abnahme und legt nur mit `publish=true` den GitHub-Release an. Die Workflows verwenden das von GitHub bereitgestellte Token; zusätzliche Repository-Secrets sind für diese drei Windows-Produkte nicht vorgesehen.

Die Releases-Ablage unter `Dokumente/Releases/Windows/<Produkt>/` füllt ausschließlich Brieftaube aus den veröffentlichten GitHub-Releases; Werkzeuge und Workflows dieses Repositorys legen dort nichts ab.

## Hilfe und Mitwirken

Bedienung, Speicherorte und Fehlerhilfe stehen in den verlinkten Produktübersichten und Anleitungen. Fehler und Vorschläge bitte mit Produktversion, reproduzierbaren Schritten und synthetischen Beispieldaten an die Projektverantwortlichen richten; keine privaten Moddaten oder Zugangsschlüssel weitergeben. Beiträge richten sich nach den [Projektregeln](agent-rules.json). Ein Issue-Tracker für dieses neue Monorepository ist noch nicht eingerichtet.

## Lizenz und Verantwortliche

Für den eigenen Code der drei Produkte ist derzeit keine Lizenz festgelegt; die Bedingungen für Weitergabe und Wiederverwendung sind offen. Fremdbestandteile behalten ihre jeweiligen Lizenzen; Hinweise stehen beim [Anno-Bereich](project/anno117-mod-tool/THIRD_PARTY_NOTICES.md) und bei [Sims4-Translate](project/sims4-translate/THIRD_PARTY_NOTICES.md). Die Verantwortlichen der Produkte nennen die jeweiligen Übersichten. Alle Programme sind unabhängig von den Rechteinhabern der jeweiligen Spiele.
