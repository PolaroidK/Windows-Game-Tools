# Entwicklung und Prüfung

Die Anwendung und ihre Werkzeuge sind vollständig in C# geschrieben. Das Windows-Frontend verwendet WPF und .NET 10. Persönliche Daten und Testprofile liegen außerhalb der Quellen. Es werden keine Python-, Qt- oder npm-Laufzeiten benötigt.

## Aufbau

| Bereich | Inhalt |
| --- | --- |
| `project/sims4-translate/src/Sims4Translate.Core` | DBPF/STBL, DCT/CSV, Sprachregeln, Wörterbuch, Arbeitsstände, Mods, Online-Dienste |
| `project/sims4-translate/src/Sims4Translate` | WPF-Oberfläche, Dialoge, gemeinsames Designsystem |
| `project/sims4-translate/data` | Wortwörterbuch, getrennter geprüfter Modtext-Speicher, Inhaltsregeln und Sprachregeln |
| `project/sims4-translate/assets` | Logo-Original, PNG, mehrstufiges ICO, Erzeugungshinweise |
| `project/sims4-translate/tests` | Kernprüfungen, Sprach-Vergleichsfälle und WPF-Funktionstests |
| `project/sims4-translate/tools` | Build, Icon-Konvertierung, Installationsprüfung, C#-Stapelwerkzeuge |
| `project/sims4-translate/installer` | Inno-Setup-Eingabe |
| `build` | Temporäre Compiler-, Publish- und Prüfausgaben |
| `build/sims4-translate/delivery/` | Lokal gebautes Setup für die Prüfung |

## Voraussetzungen und Befehle

Windows x64, .NET SDK 10.0.403 (Patchauswahl über `global.json`), PowerShell 7 und Inno Setup 6.7 oder neuer innerhalb Version 6. SDK: [Microsoft .NET](https://dotnet.microsoft.com/download/dotnet/10.0), Installer-Compiler: [Inno Setup](https://jrsoftware.org/isdl.php). `NuGet.Config` verwendet ausschließlich den öffentlichen NuGet-Feed; die gepackte Laufzeit ist auf 10.0.14 festgelegt. Die fest installierte Endnutzeranwendung enthält ihre .NET-Laufzeit selbst.

```powershell
dotnet run --project project/sims4-translate/tests/Sims4Translate.Tests/Sims4Translate.Tests.csproj -c Release
dotnet run --project project/sims4-translate/tests/Sims4Translate.UiTests/Sims4Translate.UiTests.csproj -c Release
pwsh -File project/sims4-translate/Build.ps1
pwsh -File project/sims4-translate/tools/test-installer.ps1
```

Der Build prüft Struktur und lokale Regeln, baut alle eigenen Werkzeuge, führt Kern- und WPF-Tests aus, packt die eigenständige Anwendung unter `build/sims4-translate/installer-input`, prüft diese Fassung und baut die Setup-EXE. Bestehende Logo-Dateien bleiben unverändert. Ihre bewusste Neuerzeugung ist über `dotnet run --project project/sims4-translate/tools/BrandAssets -c Release -- project/sims4-translate/assets` möglich. Der normale Build verändert die persönliche Releaseablage nicht; `-SkipDesktopExport` bleibt als kompatibler Aufruf ohne zusätzliche Wirkung erhalten.

Die Installationsprüfung verwendet dieselbe Setup-EXE aus `build/sims4-translate/delivery/`, einen eigenen Testordner und eine pro Lauf zufällige Test-App-ID. Sie prüft den separaten Windows-Eintrag, Wiederinstallation mit Dateierhalt, installierte Laufzeitlizenzen, Package-Bearbeitung, Wörterbuch, eingebettetes Icon, echten WPF-Erststart mit `--data-dir` und anschließende Deinstallation. Das normale AppId bleibt unverändert. Testinstallationen erzeugen keine Verknüpfungen und schließen keine vorhandene produktive Anwendung. Persönliche Daten werden weder gelesen noch gelöscht. Eigene Testprofile und abgeschlossene Prüfausgaben werden lokal in den Papierkorb verschoben; auf kurzlebigen GitHub-Runnern direkt entfernt.

## Prüfung der Funktionen

Die Sprach-Vergleichsfälle halten das Verhalten der übernommenen Regeln fest. Weitere Tests erzeugen eigene DBPF-/STBL-/DCT-/CSV-Dateien und prüfen unter anderem Fremdressourcenerhalt, deutsche Locale, Unicode/Flags, korrupte Längen, Sicherungen, atomare Ausgaben, doppelte Wörterbucheinträge, Lernen, Prüfstände, Konflikte beim Sortieren und Online-Antwortvalidierung.

Die WPF-Tests instanziieren echte Controls und betätigen die Ereignisse der Anwendung auf einem STA-Dispatcher. Sie verwenden ein isoliertes Benutzerprofil und nachgebildetes HTTP. Echte Google-/Groq-Konten und die privaten Mods werden für diese Tests nicht benötigt. Zusätzlich lässt sich die veröffentlichte EXE mit `--smoke-test <isolierter Ordner>` auf eingebettete Ressourcen und Package-Bearbeitung prüfen. `--data-dir <Ordner>` startet die Oberfläche mit einem getrennten Profil.

## C#-Stapelwerkzeuge

```powershell
dotnet run --project project/sims4-translate/tools/Sims4Translate.Tools -- dct-export dictionary.dct dictionary.csv
dotnet run --project project/sims4-translate/tools/Sims4Translate.Tools -- dct-build dictionary.csv dictionary.dct
dotnet run --project project/sims4-translate/tools/Sims4Translate.Tools -- dct-merge merged.dct first.dct second.csv
dotnet run --project project/sims4-translate/tools/Sims4Translate.Tools -- audit 'C:\Testmods' 'C:\Prüfung\audit.csv'
dotnet run --project project/sims4-translate/tools/Sims4Translate.Tools -- split-vocabulary mixed.dct words.dct mod-texts.json
dotnet run --project project/sims4-translate/tools/Sims4Translate.Tools -- migrate-vocabulary 'C:\Testprofil'
```

`dct-build` und `dct-merge` unterstützen `--raw` für reine Zlib-Nutzdaten. Auch die Werkzeuge führen Wörterbücher nach dem normalisierten Ausgangsbegriff zusammen.

`split-vocabulary` trennt Wörter, vollständige Modtexte und technische Reste. `migrate-vocabulary` führt die Anwendungsmigration in einem ausdrücklich gewählten Profil aus. Ganze Texte werden ausschließlich als geprüfter vollständiger Treffer angewendet. `lexical-terms.json` definiert zusätzliche geprüfte feste Begriffe des Wortwörterbuchs. Die Wörterbuchhilfe innerhalb längerer Texte setzt den Status ausdrücklich auf „Teilweise“ und bewahrt geschützte Textbestandteile. Die Funktionstests prüfen die Trennung, wiederholtes Lernen, unveränderte Platzhalter/Dateinamen, das Aussondern interner Bestände und den Entzug der Freigabe bei Bearbeitung. Die Zusammensetzung des mitgelieferten Bestands beschreibt [BESTAND.md](BESTAND.md).

Ein expliziter Ordnerauftrag mit Groq benötigt die Einrichtung im angegebenen Benutzerprofil und die Option `--apply`:

```powershell
dotnet run --project project/sims4-translate/tools/Sims4Translate.Tools -- polish-folder 'C:\Testmods' 'C:\Testprofil' 'C:\Prüfung\lektorat.csv' --apply
```

Die Optionen wirken ausschließlich auf Übersetzungs-Arbeitskopien. Jede erfolgreich bearbeitete Datei erhält vor dem Speichern eine Sicherung. Online-Schlüssel niemals als Befehlsargument übergeben.

## Technische Quellen

Die Groq-Anbindung verwendet den dokumentierten [Chat-Completions-Endpunkt](https://console.groq.com/docs/api-reference) und ein konfigurierbares [Modell](https://console.groq.com/docs/model/llama-3.1-8b-instant). Antworten werden anwendungsseitig validiert. Der schlüssellose Google-Endpunkt wurde aus dem bestehenden Funktionsumfang übernommen; seine Verfügbarkeit ist keine garantierte Produkteigenschaft.

Die [interne DBPF-Kompression](https://thesims4moddersreference.org/reference/internal-compression-dbpf/) ist durch synthetische Befehlsfolgen für alle Blockarten abgesichert. Insbesondere liest Block B drei Befehlsbytes, die Literalanzahl aus dem zweiten Byte und die Rückwärtsdistanz aus dessen unteren sechs Bits und dem dritten Byte. Diese Formatkorrektur geht über die bloße Übernahme des früheren Decoders hinaus.

## Veröffentlichung

Commit, Push, Tag und GitHub-Release erfolgen nur bei einem entsprechenden Auftrag. Frühere abgeschlossene Starter-Aufträge sind keine neue Veröffentlichungsfreigabe. Keine Einzelveröffentlichung durch Build oder Tests. Der Build erzeugt keine ZIP-, Manifest-, Prüfsummen- oder portable Auslieferung. Das einzige Nutzerartefakt ist `Sims4-Translate-Setup-1.0.exe`.


## Frischer Arbeitsstand

Vom Repository-Stamm aus arbeiten. Es werden keine persönlichen Profile, API-Schlüssel, GitHub-Secrets oder bereits vorhandenen Build-Ausgaben benötigt:

```powershell
cd Windows-Game-Tools
pwsh -File project/sims4-translate/Build.ps1
pwsh -File project/sims4-translate/tools/test-installer.ps1
```

Die Tests verwenden Konsolen-Prüfprogramme; `dotnet test` ersetzt ihre dokumentierten Aufrufe nicht. Der CI-Workflow verwendet dieselben Build- und Installationsskripte, auch für Versionstags. Der Installer ist unsigniert; es gibt keinen privaten Signierschlüsselvertrag.

## Vorschau erneuern

Die Aufnahme verwendet das echte WPF-Fenster, einen eigenen temporären Benutzerbereich, vier synthetische CSV-Zeilen und nachgebildetes HTTP. Das Fenster liegt außerhalb der Arbeitsfläche und erhält weder Fokus noch Taskleisteneintrag. Es wird ausschließlich sein WPF-Inhalt gerendert, niemals der Desktop. Nach der echten Aktion „Auswahl validieren“ enthält die Statuszeile keine persönlichen Dateipfade.

```powershell
dotnet run --project project/sims4-translate/tests/Sims4Translate.UiTests/Sims4Translate.UiTests.csproj -c Release -- --capture build/sims4-translate/preview-candidate.png
```

Der Zielname muss neu sein. Die PNG-Datei visuell auf lesbare, vollständige Oberfläche und ausschließlich freigegebene Daten prüfen. Erst dann das bisherige Bild `project/sims4-translate/docs/screenshots/sims4-translate-beispielprojekt.png` in den Papierkorb verschieben und die geprüfte Datei dorthin kopieren. Die README verweist genau darauf. Das temporäre Testprofil wird auch bei Fehlern bereinigt.

## Fertiges Release zusätzlich ablegen

Nach einer gesondert beauftragten Veröffentlichung, an einem sauberen Quellstand mit genau einem passenden Versionstag:

```powershell
pwsh -File project/sims4-translate/tools/Publish-LocalRelease.ps1
```

Voraussetzungen: GitHub CLI `gh`, eigene Anmeldung und Leserechte für das betreffende Repository. Das Skript prüft den passenden lokalen Bereichstag und den GitHub-Tag sowie unveränderte Produktquellen seit dem Tag. Es lädt die veröffentlichte Setup-EXE herunter und vergleicht ihren SHA-256-Wert mit dem von GitHub gemeldeten Asset-Digest; ein separater lokaler Neubau ist dafür nicht erforderlich. Erst danach kopiert es in den bekannten Windows-Ordner Dokumente unter `Releases/Windows/Sims4-Translate`. `-Repository <Owner/Repo>` und `-DestinationDirectory <Ordner>` erlauben eigene Ziele. Der normale lokale Release-Build benötigt diese Anmeldung nicht. Es entstehen keine ZIP-, Manifest- oder Prüfsummenbeilagen.
