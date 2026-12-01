<p align="center"><img src="assets/sims4-translate.png" width="190" alt="Sims4-Translate Logo"></p>

# Sims4-Translate
![Windows](https://img.shields.io/badge/Platform-Windows-0078D6?logo=windows&logoColor=white) ![C# / .NET 10](https://img.shields.io/badge/C%23%20%2F%20.NET%2010-512BD4?logo=dotnet&logoColor=white) ![WPF](https://img.shields.io/badge/UI-WPF-512BD4?logo=windows&logoColor=white) 


Sims4-Translate ist ein Windows-Programm zum Übersetzen und Prüfen von Sims-4-Modtexten auf Deutsch. Es öffnet Package- und STBL-Texte, unterstützt DCT-/CSV-Wörterbücher und hält unfertige Übersetzungen sowie Prüfstände fest.


Dieser Bereich gehört zum Monorepository [Windows-Game-Tools](../../README.md). Der Produktstand ist Version **1.0**.
## Vorschau

Ein synthetisches CSV-Beispiel mit Originaltexten, Übersetzungen und unterschiedlichen Prüfständen.

![Sims4-Translate mit einem geöffneten synthetischen Beispielprojekt](docs/screenshots/sims4-translate-beispielprojekt.png)

## Was du damit machen kannst

- Deutsche STBL-Arbeitskopien anlegen, ohne andere Modressourcen zu verändern.
- Original und Übersetzung nebeneinander bearbeiten, suchen, filtern, ersetzen und validieren.
- Das Wortwörterbuch nutzen, eigene DCT-/CSV-Dateien ergänzen und geprüfte Begriffe ohne doppelte Ausgangseinträge lernen.
- Vollständige Modtexte in einem eigenen Bereich verwalten und ausschließlich geprüfte Fassungen als ganze Zeile übernehmen.
- Pronomen-Platzhalter, technische Begriffe und auffällige Teilübersetzungen offline nachbearbeiten.
- Optional mit Google übersetzen oder Groq zum Übersetzen und Lektorieren verwenden.
- Mods auf Übersetzungsbedarf prüfen und nach einem bestätigten Plan ordnen.

## Installation

Benötigt wird ein Windows-PC mit x64-Unterstützung: Windows 11 oder Windows 10 22H2. Die .NET-Laufzeit ist enthalten.

1. `Sims4-Translate-Setup-1.0.exe` ausführen.
2. Die feste Installation unter `%LOCALAPPDATA%\Programs\Sims4-Translate` abschließen.
3. **Sims4-Translate** über das Windows-Startmenü öffnen.

Das [Setup 1.0](https://github.com/PolaroidK/Windows-Game-Tools/releases/tag/sims4-translate/v1.0) ist auf GitHub veröffentlicht. Der Zugriff auf das private Repository erfordert eine berechtigte Anmeldung. Die geprüfte lokale Auslieferung liegt unter `Dokumente\Releases\Windows\Sims4-Translate`.

## Erste Übersetzung

1. **Package öffnen** wählen und einen Mod laden.
2. Eine **deutsche STBL-Arbeitskopie** anlegen oder fortsetzen. Alternativ lässt sich das Original bearbeiten.
3. Eine Zeile auswählen und Deutsch direkt in der Tabelle oder im unteren Textfeld bearbeiten. Im Textfeld mit **Übernehmen** bestätigen.
4. Bei Bedarf über **Übersetzung → Aus Wörterbüchern übersetzen** Wörter ergänzen oder unter **Modtexte** geprüfte vollständige Texte übernehmen. Platzhalter wie `{0.SimFirstName}` beibehalten.
5. Ergebnis prüfen, **Auswahl validieren** und **Speichern** wählen. Vor dem Überschreiben einer vorhandenen Datei wird eine `.bak`-Sicherung angelegt. **Speichern als** erhält die bisherige Datei.

Textlisten lassen sich über **Datei → CSV importieren** öffnen. Die Offline-Bearbeitung benötigt keine Einrichtung. Für Online-Funktionen Dienst und gegebenenfalls Groq-Schlüssel unter **Einstellungen** festlegen; vor dem Senden wird die Auswahl bestätigt.

Das Wörterbuch enthält 6.365 Wörter und feste Begriffe. **Wörterbuch anzeigen** durchsucht englische und deutsche Begriffe. Innerhalb einer Beschreibung ergänzt die Wörterbuchhilfe passende Wörter und kennzeichnet das Ergebnis als **teilweise übersetzt**; den Satz formulierst und prüfst du anschließend selbst. Der getrennte Bereich **Modtexte** enthält 6.622 geprüfte vollständige Texte. Ganze Dialoge und Menütexte erhöhen damit nicht die Wörterbuchanzahl. Auch Fensterleisten, Dialoge und die Datei-/Ordnerauswahl verwenden das gemeinsame Design.

## Konfiguration und Daten

Persönliche Einstellungen und Wörterbücher liegen unter `%LOCALAPPDATA%\Sims4Uebersetzer`. Der mitgelieferte Wortbestand und die geprüften vollständigen Modtexte sind getrennt. Online-Dienste sind optional; Text wird erst nach Bestätigung gesendet. Weitere Angaben stehen in der [Bedienungsanleitung](docs/BEDIENUNG.md).

## Hilfe und Mitwirken

Die Hilfe im Programm erklärt Bedienelemente, Farben und Tastenkürzel. Die [Bedienungsanleitung](docs/BEDIENUNG.md) beschreibt Arbeitskopien, Wörterbuch, persönliche Daten, Online-Aufträge und Mods-Sortierung. Fehler können den Projektverantwortlichen gemeldet werden; bitte Fehlermeldung und ein unkritisches Beispiel nennen, keine privaten Mods oder Zugangsschlüssel veröffentlichen.

## Entwicklung

Änderungen bitte mit einem nachvollziehbaren Beispiel oder Fehlerbericht abstimmen. Zum Bauen werden Windows x64, das in `global.json` angegebene .NET SDK, PowerShell 7 und Inno Setup 6.7+ benötigt. Vom Repository-Stamm startet `pwsh -File project/sims4-translate/Build.ps1` den vollständigen lokalen Build ohne persönliche Zugangsdaten. Die [Entwicklungsanleitung](docs/ENTWICKLUNG.md) enthält Build-Befehle, Funktionstests und die Struktur der Produktbereiche und Build-Ausgaben.

## Lizenz und Verantwortlicher

Verantwortlich: **BerlinAlexK93 / Benjamin Alexander Klewer**. Eine Lizenz für den eigenen Projektcode ist noch nicht festgelegt. Die [Drittanbieterhinweise](THIRD_PARTY_NOTICES.md) nennen die enthaltene Laufzeit und mitgelieferte Daten. Das Projekt ist unabhängig von Electronic Arts und Maxis.
