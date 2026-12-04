# Echte Vorschau wiederholen

Vom Repository-Stamm auf Windows mit dem deklarierten .NET-SDK:

```powershell
$env:ANNO117_MOD_STUDIO_VORSCHAU = "$PWD/project/anno117-mod-tool/docs/screenshots/mod-editor.png"
dotnet test project/anno117-mod-tool/tests/Anno117ModStudio.UiTests -c Release --filter "FullyQualifiedName~OberflaechenTests.Vorschau"
Remove-Item Env:ANNO117_MOD_STUDIO_VORSCHAU
```

Der Oberflächentest „Vorschau zeigt eine tatsächlich erzeugte ModOp“ erzeugt ein vollständig synthetisches Mod-Projekt, ergänzt mit den tatsächlichen ModOps-Funktionen eine XML-Änderung und öffnet sie im echten Editor. Erst nach Prüfung des erzeugten Inhalts wird die sichtbare Oberfläche mit `RenderTargetBitmap` bei 1280 × 820 Pixeln und 96 DPI gespeichert. Für die Ansicht werden nur die Beispielbezeichnung und ein neutraler Status angezeigt; persönliche Pfade und echte Spiel- oder Moddaten bleiben ausgeschlossen.

Die Aufnahme rendert WPF-Kontrollvorlagen außerhalb des aktiven Desktops. Ein für Kontrollvorlagen benötigtes Hilfsfenster wird ohne Aktivierung weit außerhalb des sichtbaren Bereichs erstellt. Das Prüfprofil liegt unter einem eigenen temporären `Anno117ModStudio-…`-Ordner und wird nach Abschluss gelöscht. Ohne die Umgebungsvariable bleibt die Aufnahme im Prüfordner; ein Fehler lässt den Test scheitern. Die Aufnahme ist keine Ingame-Abnahme und keine Bestätigung aller Windows-DPI-Konfigurationen.
