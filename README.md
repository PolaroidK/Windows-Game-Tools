<p align="center"><img src="project/docs/header.png" alt="Windows-Game-Tools mit den Logos von Anno 117 Mod Studio, AoE4-Cheats und Sims4-Translate" width="100%"></p>

# Windows-Game-Tools

Drei Windows-Werkzeuge für Spieler und Modder: Anno 117 Mod Studio erstellt und pflegt Mods, AoE4-Cheats erleichtert die Cheat-Eingabe und Sims4-Translate hilft beim Übersetzen und Prüfen von Modtexten. Die Programme sind eigenständig und benötigen einander nicht; Entwickler finden ihre Quellen und Prüfwege in den jeweiligen Bereichen.

![Windows x64](https://img.shields.io/badge/Plattform-Windows%20x64-0078D6) ![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white) ![C#](https://img.shields.io/badge/Sprache-C%23-512BD4)

> **Stand:** Alle drei Produkte und Installer wurden lokal gebaut und die Fachprüfungen bestanden. Für Anno und Sims bestanden auch isolierte Installerprüfungen. Der AoE-Installerlebenszyklus ist auf einem GitHub-gehosteten Runner vorgesehen und noch nicht nachgewiesen. GitHub-Workflows und Veröffentlichungen für dieses Monorepository stehen aus.

## Bereiche auf einen Blick

| Produkt | Zweck und Zielgruppe | Stand und Zugang |
| --- | --- | --- |
| [Anno 117 Mod Studio](project/anno117-mod-tool/UEBERBLICK.md) | Mod-Projekte für Anno 117 erstellen und bearbeiten; für Spieler und Modder | 1.0 · lokaler Prüfbuild, neues Release ausstehend |
| [AoE4-Cheats](project/aoe-iv/UEBERBLICK.md) | Cheats in Age of Empires IV über Tastenkürzel eingeben; für Spieler | 1.0 · lokaler Prüfbuild, neues Release ausstehend |
| [Sims4-Translate](project/sims4-translate/UEBERBLICK.md) | Sims-4-Modtexte übersetzen und prüfen; für Übersetzer und Modder | 1.0 · lokaler Prüfbuild, neues Release ausstehend |

Den Header erzeugt `pwsh -File project/tools/Update-Header.ps1` mit ImageMagick aus den Produktlogos. Die folgenden Vorschauen zeigen echte Programmoberflächen mit synthetischen Beispieldaten. Die Produktübersichten enthalten detaillierte Bedienung und weitere Anleitungen.

## Anno 117 Mod Studio

![Anno 117 Mod Studio mit einem synthetischen Hafenprojekt](project/anno117-mod-tool/docs/screenshots/mod-editor.png)

Das Werkzeug erstellt Mod-Projekte, sucht Spielassets und erzeugt XML-ModOps. Es kann bestehende Mods als Projektkopie bearbeiten, prüfen, paketieren und im Spiel installieren; die Spielarchive werden nur gelesen. Eine Strukturprüfung garantiert keine Funktion im Spiel.

**Voraussetzungen:** Windows x64 und für eigene Mods eine Anno-117-Installation. Die .NET-Laufzeit ist im Setup enthalten. **Zugang und Installation:** Ein Release für dieses Monorepository steht noch aus. Ein lokaler Prüfbuild erzeugt `Anno117ModStudio-1.0-win-x64-Setup.exe` unter `build/anno117-mod-tool/delivery/`. Das Setup installieren und über das Startmenü öffnen. **Erste Schritte:** Mod-Projekt erstellen, Asset auswählen, Änderung speichern und vor dem Installieren Struktur und Verhalten im Spiel prüfen. [Produktüberblick](project/anno117-mod-tool/UEBERBLICK.md) · [Bedienung](project/anno117-mod-tool/docs/Bedienung.md)

## AoE4-Cheats

![AoE4-Cheats mit synthetischer Standardbelegung](project/aoe-iv/docs/screenshots/aoe4-cheats-hauptfenster.png)

AoE4-Cheats sendet 17 vorbelegte Cheats per Tastenkombination über den Spielchat. Belegungen und ein Overlay lassen sich anpassen; das Programm läuft im Infobereich und nutzt die Zwischenablage nicht.

**Voraussetzungen:** Windows x64, Age of Empires IV und eine Partie mit aktivierten Cheats; die Laufzeit ist enthalten und das Setup benötigt Administratorrechte. **Zugang und Installation:** Ein Release für dieses Monorepository steht noch aus. Der lokale Prüfbuild erzeugt `build/aoe-iv/delivery/AoE4-Cheats-Setup.exe`. Nach Installation das Programm im Infobereich öffnen. **Erste Schritte:** Spiel in den Vordergrund holen und eine vorbelegte Kombination verwenden; die Übersicht zeigt die Belegung. [Produktüberblick](project/aoe-iv/UEBERBLICK.md) · [Bedienung](project/aoe-iv/AoE4-Cheat-Tasten/BEDIENUNG.md)

## Sims4-Translate

![Sims4-Translate mit einem synthetischen Beispielprojekt](project/sims4-translate/docs/screenshots/sims4-translate-beispielprojekt.png)

Sims4-Translate bearbeitet Package- und STBL-Texte, unterstützt Wörterbücher, Prüfstände und Platzhalter. Google und Groq sind optionale Online-Hilfen; Texte werden erst nach Bestätigung gesendet.

**Voraussetzungen:** Windows 11 oder Windows 10 22H2 mit x64; die Laufzeit ist im Setup enthalten. **Zugang und Installation:** Ein Release für dieses Monorepository steht noch aus. Der lokale Prüfbuild erzeugt `build/sims4-translate/delivery/Sims4-Translate-Setup-1.0.exe`. Setup ausführen und das Programm über das Startmenü öffnen. **Erste Schritte:** Package öffnen, eine deutsche STBL-Arbeitskopie anlegen, Übersetzung prüfen und speichern. [Produktüberblick](project/sims4-translate/UEBERBLICK.md) · [Bedienung](project/sims4-translate/docs/BEDIENUNG.md)

## Entwicklung und Prüfung

Die Produkte werden unabhängig versioniert; jeder Bereich hat eigene Quellen, Tests und einen eigenen Installer. Gemeinsame Werkzeuge liegen unter `project/tools/`, temporäre Ausgaben unter `build/<bereich>/`. Für Builds werden Windows x64, das jeweils angegebene .NET-10-SDK und PowerShell 7 benötigt; AoE4-Cheats und Sims4-Translate verwenden zusätzlich Inno Setup 6. Die Bereichsanleitungen nennen genaue Versionen und Prüfungen.

Aus dem Repository-Stamm:

```powershell
pwsh -File project/anno117-mod-tool/tools/Build-WindowsInstaller.ps1
pwsh -File project/aoe-iv/Build.ps1
pwsh -File project/sims4-translate/Build.ps1
```

[Anno: Entwicklung und Prüfung](project/anno117-mod-tool/docs/Entwicklung.md) · [AoE: Entwicklung und Build](project/aoe-iv/docs/entwicklung.md) · [Sims: Entwicklung und Prüfung](project/sims4-translate/docs/ENTWICKLUNG.md)

Ein normaler lokaler Build veröffentlicht nichts und verändert nicht die persönliche Releaseablage. Die vorgesehenen Bereichstags folgen `<bereich>/v<Produktversion>`; eine Veröffentlichung muss eigens beauftragt werden und der zugehörige GitHub-Workflow ist noch nicht geprüft.

## GitHub und lokale Releaseablage

Die drei Release-Workflows prüfen jeweils den zugehörigen Bereichstag. Ein Tag-Push führt Prüfungen aus; die eigentliche Veröffentlichung erfordert einen manuellen Workflow-Start mit `publish=true` und dem passenden Tag. Die Workflows verwenden das von GitHub bereitgestellte Token; zusätzliche Repository-Secrets sind für diese drei Windows-Produkte nicht vorgesehen. Ein echter GitHub-Lauf steht noch aus.

Nach einer beauftragten Veröffentlichung übertragen die drei `Publish-LocalRelease.ps1`-Werkzeuge den veröffentlichten Installer in den jeweiligen Ordner unter `Dokumente/Releases/Windows/`. Sie prüfen Bereichstag, sauberen Arbeitsstand und GitHub-Asset-Digest; Anno prüft zusätzlich seine veröffentlichte Prüfsummendatei. Änderungen an anderen Produktbereichen blockieren die Ablage nicht. GitHub CLI und Leserechte auf das Repository sind erforderlich.

## Hilfe und Mitwirken

Bedienung, Speicherorte und Fehlerhilfe stehen in den verlinkten Produktübersichten und Anleitungen. Fehler und Vorschläge bitte mit Produktversion, reproduzierbaren Schritten und synthetischen Beispieldaten an die Projektverantwortlichen richten; keine privaten Moddaten oder Zugangsschlüssel weitergeben. Beiträge richten sich nach den [Projektregeln](agent-rules.json). Ein Issue-Tracker für dieses neue Monorepository ist noch nicht eingerichtet.

## Lizenz und Verantwortliche

Für den eigenen Code der drei Produkte ist derzeit keine Lizenz festgelegt; die Bedingungen für Weitergabe und Wiederverwendung sind offen. Fremdbestandteile behalten ihre jeweiligen Lizenzen; Hinweise stehen beim [Anno-Bereich](project/anno117-mod-tool/docs/THIRD_PARTY_NOTICES.md) und bei [Sims4-Translate](project/sims4-translate/THIRD_PARTY_NOTICES.md). Die Verantwortlichen der Produkte nennen die jeweiligen Übersichten. Alle Programme sind unabhängig von den Rechteinhabern der jeweiligen Spiele.
