# Entwicklung und Prüfung

Die Anwendung und ihre Werkzeuge sind vollständig in C# geschrieben. Das Windows-Frontend verwendet WPF und .NET 10. Persönliche Daten und Testprofile liegen außerhalb der Quellen. Es werden keine Python-, Qt- oder npm-Laufzeiten benötigt.

## Voraussetzungen

Windows x64, .NET SDK 10.0.403 (Patchauswahl über `global.json`) und PowerShell 7. SDK: [Microsoft .NET](https://dotnet.microsoft.com/download/dotnet/10.0). `NuGet.Config` verwendet ausschließlich den öffentlichen NuGet-Feed; darüber kommt auch das WiX-Toolset (`WixToolset.Sdk` 6.0.2) für das MSI. Ein separat installierter Installer-Compiler wird nicht benötigt. Die gepackte Laufzeit ist auf 10.0.14 festgelegt; die installierte Anwendung enthält ihre .NET-Laufzeit selbst.

## Einrichtung

Vom Repository-Stamm aus arbeiten. Es werden keine persönlichen Profile, API-Schlüssel, GitHub-Secrets oder bereits vorhandenen Build-Ausgaben benötigt:

```powershell
cd Windows-Game-Tools
dotnet build project/sims4-translate/src/Sims4Translate/Sims4Translate.csproj -c Release
```

`--data-dir <Ordner>` startet die Oberfläche mit einem getrennten Profil. Ein normaler Start ohne diese Angabe verwendet das persönliche Profil und übernimmt dabei ein vorhandenes Profil der Version 1.0.

## Aufbau

| Bereich | Inhalt |
| --- | --- |
| `project/sims4-translate/src/Sims4Translate.Core` | DBPF/STBL, DCT/CSV, Sprachregeln, Wörterbuch, Arbeitsstände, Mods, Online-Dienste |
| `project/sims4-translate/src/Sims4Translate` | WPF-Oberfläche, Dialoge, gemeinsames Designsystem |
| `project/sims4-translate/data` | Wortwörterbuch, getrennter geprüfter Modtext-Speicher, Inhaltsregeln und Sprachregeln; Zusammensetzung in [BESTAND.md](BESTAND.md) |
| `project/sims4-translate/assets` | Logo-Original, PNG und mehrstufiges ICO |
| `project/sims4-translate/installer` | WiX-Projekt des MSI (`Package.wxs`, `Sims4Translate.Installer.wixproj`) |
| `project/sims4-translate/tests` | xUnit-Tests: `Sims4Translate.Tests` (Kern, Sprach-Vergleichsfälle, Abnahme) und `Sims4Translate.UiTests` (WPF) |
| `project/sims4-translate/testplan.json` | Funktionseinheiten der Teststufe 3 |
| `project/sims4-translate/tools` | Icon-Konvertierung `BrandAssets`, C#-Stapelwerkzeuge |
| `build/sims4-translate/` | Temporäre Compiler-, Publish- und Prüfausgaben |
| `build/sims4-translate/delivery/` | Lokal gebautes MSI |

Die technische Kennung ist `de.solvex.sims4translate`. Sie benennt das Profil `%LOCALAPPDATA%\de.solvex.sims4translate` und den Registrierungsschlüssel `HKLM\Software\Solvex\de.solvex.sims4translate` für die Wahl der Desktop-Verknüpfung. `UserStore.TakeOverPreviousRoot` verschiebt beim ersten normalen Start das bis Version 1.0 genutzte Profil `%LOCALAPPDATA%\Sims4Uebersetzer` vollständig an den neuen Ort, solange dort noch nichts liegt. Prüfläufe mit `--data-dir` oder `--smoke-test` übernehmen nichts.

## Bauen

Die Testprojekte bauen die Anwendung und beide Werkzeuge mit (siehe [Prüfen](#prüfen)). Das MSI:

```powershell
dotnet build project/sims4-translate/installer/Sims4Translate.Installer.wixproj -c Release --no-incremental -o build/sims4-translate/delivery
```

Das WiX-Projekt veröffentlicht die Anwendung selbst als eigenständige Ein-Datei-EXE für win-x64 und verpackt sie mit `THIRD_PARTY_NOTICES.md` und den Lizenztexten (Ordner `Lizenzen`). `--no-incremental` ist nötig, weil geänderte Anwendungsquellen keine Eingabe des WiX-Projekts sind. `-p:Version=<Version>` setzt nur die Paketversion. Das MSI (Hersteller Solvex, `UpgradeCode` 3CF0D9A5-DBA5-41DD-BCE1-CC317D6D134B) installiert für alle Benutzer nach `%ProgramFiles%\Solvex\Sims4-Translate`, legt einen Startmenüeintrag und mit `DESKTOPSHORTCUT=1` eine Desktop-Verknüpfung an. Eine Installation des früheren Setups im Profil des installierenden Kontos (`{065D6BCA-5FF6-4C20-A9F8-946BEF2FF126}_is1`) entfernt es still mit deren Deinstallationsprogramm.

Bestehende Logo-Dateien bleiben unverändert. `sims4-translate-source.png` ist das Logo-Original, erzeugt mit einem Bildgenerator mit transparenter Ausgabe; `sims4-translate.png` ist die 512-Pixel-Ableitung für Überblick und Oberfläche, `sims4-translate.ico` enthält 16 bis 256 Pixel für Programm, Fenster und Installationspaket. Das gemeinsame WPF-Design in `Design/DesignSystem.xaml` übernimmt Nachtblau, Saphirblau, Grün und Elfenbein aus dem Logo. Eine bewusste Neuerzeugung der Ableitungen ist über `dotnet run --project project/sims4-translate/tools/BrandAssets -c Release -- project/sims4-translate/assets` möglich. Verwendeter Prompt des Originals:

```text
Use case: logo-brand. Asset type: Windows desktop application icon and README emblem for Sims4-Translate, a German Sims 4 package translation editor. Create a polished, distinctive compact emblem: two overlapping translation speech bubbles with a small faceted green diamond crystal above the join, conveying language exchange and Sims mod translations. Main palette: deep midnight navy, bright sapphire blue, saturated emerald green (not mint), and warm ivory. Clean dimensional vector-like illustration, crisp silhouettes, readable at 32 pixels, generous transparent padding, centered square composition. No text, no letters, no watermark, no EA or Sims wordmark. Transparent background.
```

### C#-Stapelwerkzeuge

```powershell
dotnet run --project project/sims4-translate/tools/Sims4Translate.Tools -- dct-export dictionary.dct dictionary.csv
dotnet run --project project/sims4-translate/tools/Sims4Translate.Tools -- dct-build dictionary.csv dictionary.dct
dotnet run --project project/sims4-translate/tools/Sims4Translate.Tools -- dct-merge merged.dct first.dct second.csv
dotnet run --project project/sims4-translate/tools/Sims4Translate.Tools -- audit 'C:\Testmods' 'C:\Prüfung\audit.csv'
dotnet run --project project/sims4-translate/tools/Sims4Translate.Tools -- split-vocabulary mixed.dct words.dct mod-texts.json
dotnet run --project project/sims4-translate/tools/Sims4Translate.Tools -- migrate-vocabulary 'C:\Testprofil'
```

`dct-build` und `dct-merge` unterstützen `--raw` für reine Zlib-Nutzdaten. Auch die Werkzeuge führen Wörterbücher nach dem normalisierten Ausgangsbegriff zusammen.

`split-vocabulary` trennt Wörter, vollständige Modtexte und technische Reste. `migrate-vocabulary` führt die Anwendungsmigration in einem ausdrücklich gewählten Profil aus. Ganze Texte werden ausschließlich als geprüfter vollständiger Treffer angewendet. `lexical-terms.json` definiert zusätzliche geprüfte feste Begriffe des Wortwörterbuchs. Die Wörterbuchhilfe innerhalb längerer Texte setzt den Status ausdrücklich auf „Teilweise“ und bewahrt geschützte Textbestandteile.

Ein expliziter Ordnerauftrag mit Groq benötigt die Einrichtung im angegebenen Benutzerprofil und die Option `--apply`:

```powershell
dotnet run --project project/sims4-translate/tools/Sims4Translate.Tools -- polish-folder 'C:\Testmods' 'C:\Testprofil' 'C:\Prüfung\lektorat.csv' --apply
```

Die Optionen wirken ausschließlich auf Übersetzungs-Arbeitskopien. Jede erfolgreich bearbeitete Datei erhält vor dem Speichern eine Sicherung. Online-Schlüssel niemals als Befehlsargument übergeben.

### Technische Quellen

Die Groq-Anbindung verwendet den dokumentierten [Chat-Completions-Endpunkt](https://console.groq.com/docs/api-reference) und ein konfigurierbares [Modell](https://console.groq.com/docs/model/llama-3.1-8b-instant). Antworten werden anwendungsseitig validiert. Der schlüssellose Google-Endpunkt wurde aus dem bestehenden Funktionsumfang übernommen; seine Verfügbarkeit ist keine garantierte Produkteigenschaft.

Die [interne DBPF-Kompression](https://thesims4moddersreference.org/reference/internal-compression-dbpf/) ist durch synthetische Befehlsfolgen für alle Blockarten abgesichert. Insbesondere liest Block B drei Befehlsbytes, die Literalanzahl aus dem zweiten Byte und die Rückwärtsdistanz aus dessen unteren sechs Bits und dem dritten Byte.

## Prüfen

```powershell
pwsh project/tools/dotnet-tests/Test-Stufen.ps1 -Bereich sims4-translate -Stufe 1
pwsh project/tools/dotnet-tests/Test-Stufen.ps1 -Bereich sims4-translate -Stufe 2
pwsh project/tools/dotnet-tests/Test-Stufen.ps1 -Bereich sims4-translate -Stufe 3 -Alle
pwsh project/tools/dotnet-tests/Test-Stufen.ps1 -Bereich sims4-translate -Stufe 4
```

Geprüft wird mit den xUnit-Projekten `tests/Sims4Translate.Tests` und `tests/Sims4Translate.UiTests` über den Baustein `dotnet-tests` ([gemeinsame Entwicklung](../../docs/ENTWICKLUNG.md)). Stufe 1 (`Grundlagen`) prüft Profilübernahme und atomare Dateien, Stufe 2 (`Grundtest`) eine deutsche Arbeitskopie einer Mod sowie Aufbau und Package-Bearbeitung der echten Oberfläche. Stufe 3 führt die Einheiten aus `testplan.json` aus: `formate`, `sprachregeln`, `woerterbuch`, `modtexte`, `pakete`, `speicher`, `mod-ordner`, `online` und `oberflaeche`; ohne `-Alle` nur die seit `TEST_BASIS` beziehungsweise `origin/main` geänderten. Stufe 4 baut im Abnahme-Test das MSI, prüft Name, Produktname und Version der verpackten Anwendung und deren `--smoke-test` (eingebettete Ressourcen, Package-Bearbeitung, Wörterbuch und Icon) und führt danach die Installer-Abnahme aus. Testausgaben liegen unter `build/sims4-translate/tests/` und werden direkt gelöscht.

Die Sprach-Vergleichsfälle halten das Verhalten der übernommenen Regeln fest. Weitere Tests erzeugen eigene DBPF-/STBL-/DCT-/CSV-Dateien und prüfen unter anderem Fremdressourcenerhalt, deutsche Locale, Unicode/Flags, korrupte Längen, Sicherungen, atomare Ausgaben, doppelte Wörterbucheinträge, Lernen, Prüfstände, die Übernahme des bisherigen Profils, Konflikte beim Sortieren und Online-Antwortvalidierung.

Die WPF-Tests instanziieren echte Controls und betätigen die Ereignisse der Anwendung auf einem STA-Dispatcher. Jeder Test verwendet ein eigenes Hauptfenster, ein isoliertes Benutzerprofil und nachgebildetes HTTP; ein gesetzter `GROQ_API_KEY` wird im Testprozess geleert. Echte Google-/Groq-Konten und die privaten Mods werden für diese Tests nicht benötigt.

Die Installer-Abnahme des Bausteins windows-release (Stufe 4) baut das MSI in einer älteren und der aktuellen Version und prüft auf einem GitHub-Runner Installation, Update mit genau einem Eintrag unter „Installierte Apps“ und Deinstallation. Lokal baut sie nur und bricht danach bewusst ab.

### Abnahme

- [ ] Installation des MSI bei vorhandener Installation des früheren Setups: genau ein Eintrag „Sims4-Translate“ unter „Installierte Apps“, Programm unter `%ProgramFiles%\Solvex\Sims4-Translate`, alter Ordner `%LOCALAPPDATA%\Programs\Sims4-Translate` entfernt.
- [ ] Erster Start: Wörterbücher, `settings.ini` und unfertige Arbeit sind vorhanden; das Profil liegt unter `%LOCALAPPDATA%\de.solvex.sims4translate`, der alte Ordner ist verschwunden.
- [ ] Fenstertitel beziehungsweise Info zeigt die neue Version; ein echtes Package lässt sich öffnen, übersetzen und speichern.
- [ ] Ohne Netz bleibt die Offline-Bearbeitung nutzbar; Online-Dienste melden den Fehler verständlich.
- [ ] Update auf eine spätere Version erhält Profil und Desktop-Verknüpfungswahl.
- [ ] Deinstallation entfernt Programm und Verknüpfungen; das persönliche Profil bleibt erhalten.

## Vorschau

Aufnahme und Prüfung von `docs/screenshots/sims4-translate-beispielprojekt.png` beschreibt [VORSCHAU.md](VORSCHAU.md).

## Version und Release

Commit, Push, Tag und GitHub-Release erfolgen nur bei einem entsprechenden Auftrag. Der Build erzeugt keine ZIP-, Manifest-, Prüfsummen- oder portable Auslieferung. Das einzige Nutzerartefakt ist `Sims4-Translate-<Version>.msi`.

Die Versionsstelle ist `<Version>` in `project/sims4-translate/Directory.Build.props`, der Bereichstag `sims4-translate/v<Version>`. Der Text des aktuellen Releases steht in [RELEASE_NOTES.md](RELEASE_NOTES.md), ältere Fassungen in [CHANGELOG.md](../CHANGELOG.md). Ein Tag-Push veröffentlicht nichts. Der Release-Weg `sims4-translate-release.yml` wird manuell auf dem bestehenden Bereichstag gestartet (Eingabe `tag` mit demselben Wert). Er prüft Tag, Versionsstelle und erste Zeile der Release-Notes mit `project/tools/release_state.py`, führt parallel den Prüfweg `sims4-translate-check.yml` aus, führt Stufe 4 aus, baut dabei das MSI mit der Installer-Abnahme und prüft Installation, Update und Deinstallation. Nur mit `publish=true` und wenn alle Jobs grün sind, legt er den GitHub-Release „Sims4-Translate <Version>“ mit `docs/RELEASE_NOTES.md` und dem MSI an; vorhandene Releases werden nicht überschrieben.

Die Releases-Ablage unter `<Dokumente>/Releases` füllt ausschließlich Brieftaube aus dem veröffentlichten GitHub-Release; Werkzeuge und Workflows dieses Repositorys legen dort nichts ab, lokale Builds bleiben unter `build/`.

## CI

`sims4-translate-check.yml` läuft bei jedem Push und Pull Request mit Änderungen unter `project/sims4-translate/`, an den Teststufen oder an der Installer-Abnahme. Er ruft den gemeinsamen Prüfablauf `repository-dotnet-check.yml` auf, der auf einem Windows-Runner die Stufen 1 bis 3 ausführt; Stufe 3 wählt die Einheiten nach der Änderung gegen den vorherigen Stand. Die Installer-Abnahme mit Installation, Update und Deinstallation läuft als Stufe 4 im Release-Weg. Regeldatei und Dokumentationsverweise prüft die Stammprüfung in `repository-check.yml`. Der Installer ist unsigniert; es gibt keinen privaten Signierschlüsselvertrag.
