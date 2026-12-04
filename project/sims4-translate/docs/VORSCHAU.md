# Vorschau erneuern

Die Aufnahme verwendet das echte WPF-Fenster, einen eigenen temporären Benutzerbereich, vier synthetische CSV-Zeilen und nachgebildetes HTTP. Das Fenster liegt außerhalb der Arbeitsfläche und erhält weder Fokus noch Taskleisteneintrag. Es wird ausschließlich sein WPF-Inhalt gerendert, niemals der Desktop. Nach der echten Aktion „Auswahl validieren“ enthält die Statuszeile keine persönlichen Dateipfade.

Vom Repository-Stamm:

```powershell
$env:SIMS4_TRANSLATE_VORSCHAU = "$PWD/build/sims4-translate/preview-candidate.png"
dotnet test project/sims4-translate/tests/Sims4Translate.UiTests -c Release --filter "FullyQualifiedName~VorschauTests"
Remove-Item Env:SIMS4_TRANSLATE_VORSCHAU
```

Der Oberflächentest „Vorschau des Hauptfensters lässt sich rendern“ läuft ohne die Variable auch in Teststufe 3 und rendert dann nur in den Speicher. Der Zielname muss neu sein. Die PNG-Datei visuell auf lesbare, vollständige Oberfläche und ausschließlich freigegebene Daten prüfen. Erst dann das bisherige Bild `project/sims4-translate/docs/screenshots/sims4-translate-beispielprojekt.png` in den Papierkorb verschieben und die geprüfte Datei dorthin kopieren. Der Überblick verweist genau darauf. Das Testprofil unter `build/sims4-translate/tests/` wird auch bei Fehlern gelöscht.
