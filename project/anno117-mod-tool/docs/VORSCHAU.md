# Echte Vorschau wiederholen

Vom Repository-Stamm auf Windows mit dem deklarierten .NET-SDK:

```powershell
dotnet run --project project/anno117-mod-tool/tests/Anno117ModStudio.UiChecks -c Release -- --capture project/anno117-mod-tool/docs/screenshots/mod-editor.png
```

Das vorhandene WPF-Prüfprogramm erzeugt ein vollständig synthetisches Mod-Projekt, ergänzt mit den tatsächlichen ModOps-Funktionen eine XML-Änderung und öffnet sie im echten Editor. Erst nach Prüfung des erzeugten Inhalts wird die sichtbare Oberfläche mit `RenderTargetBitmap` bei 1280 × 820 Pixeln und 96 DPI gespeichert. Für die Ansicht werden nur die Beispielbezeichnung und ein neutraler Status angezeigt; persönliche Pfade und echte Spiel- oder Moddaten bleiben ausgeschlossen.

Die Aufnahme rendert WPF-Kontrollvorlagen außerhalb des aktiven Desktops. Ein für Kontrollvorlagen benötigtes Hilfsfenster wird ohne Aktivierung weit außerhalb des sichtbaren Bereichs erstellt. Das Prüfprofil liegt unter einem eigenen temporären `Anno117ModStudio-…`-Ordner und wird nach Abschluss in den Papierkorb verschoben. Ein Fehler liefert einen Fehlerstatus. Die Aufnahme ist keine Ingame-Abnahme und keine Bestätigung aller Windows-DPI-Konfigurationen.
