<p align="center"><img src="project/docs/header.svg" alt="Windows-Game-Tools – Werkzeuge für Spiele und Mods"></p>

# Windows-Game-Tools

Werkzeuge für Spiele und Mods. Die Produkte werden unabhängig voneinander versioniert und ausgeliefert.

> **Prüfstand:** Alle drei Produkte und Installer wurden lokal gebaut. Die Fachprüfungen sowie die isolierten Installerprüfungen für Anno und Sims bestanden. Der Installationslebenszyklus von AoE4-Cheats wird auf einem GitHub-gehosteten Runner geprüft. GitHub-Läufe und Veröffentlichungen stehen noch aus.

## Vorschau

![AoE4-Cheats mit der Übersicht über Tastenkürzel](project/aoe-iv/docs/screenshots/aoe4-cheats-hauptfenster.png)

## Bereiche auf einen Blick

| Bereich | Zweck | Version und Download |
| --- | --- | --- |
| [Anno 117 Mod Studio](project/anno117-mod-tool/PRODUKTUEBERBLICK.md) | Mods für Anno 117 erstellen und pflegen | 1.0 |
| [AoE4-Cheats](project/aoe-iv/PRODUKTUEBERBLICK.md) | Cheats für Age of Empires IV per Tastenkürzel | 1.0 · [Bisheriger Release](https://github.com/PolaroidK/Windows-AoE-IV/releases/tag/v1.0) |
| [Sims4-Translate](project/sims4-translate/PRODUKTUEBERBLICK.md) | Sims-4-Modtexte übersetzen und prüfen | 1.0 |

## Entwicklung und Auslieferung

Die Bereiche besitzen eigene Build- und Prüfwege. Aus dem Repository-Stamm unter Windows:

```powershell
pwsh -File project/anno117-mod-tool/tools/Build-WindowsInstaller.ps1
pwsh -File project/aoe-iv/Build.ps1
pwsh -File project/sims4-translate/tools/build.ps1
```

Die Produkthinweise beschreiben die Voraussetzungen und weiteren Prüfungen. Die erzeugten Setups liegen jeweils unter `build/<bereich>/delivery/`. Veröffentlichungen und die anschließende lokale Ablage erfolgen je Produkt und Version nach den jeweiligen Produktregeln.
