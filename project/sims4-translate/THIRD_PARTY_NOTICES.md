# Drittanbieterhinweise

Sims4-Translate verwendet .NET 10 und WPF. Die eigenständige Windows-Installation enthält die .NET-Laufzeit. Die übernommenen Microsoft-Lizenztexte liegen unter `project/sims4-translate/licenses/` und werden unter `Lizenzen` mitinstalliert: `dotnet-LICENSE.txt`, `dotnet-ThirdPartyNotices.txt` und `windowsdesktop-LICENSE.txt`. Diese Texte stammen unverändert aus den offiziellen NuGet-Laufzeitpaketen `Microsoft.NETCore.App.Runtime.win-x64` und `Microsoft.WindowsDesktop.App.Runtime.win-x64` in Version 10.0.14.

Das WiX-Toolset (`WixToolset.Sdk` 6.0.2, Microsoft Reciprocal License) erstellt beim Build das Windows-Installationspaket; es gehört zur Entwicklungsumgebung und wird nicht mit der Anwendung ausgeliefert. Die C#-Quellen verwenden keine zusätzlichen NuGet-Pakete. Python, PySide6/Qt, PyInstaller und cx_Freeze sind keine Komponenten dieser Anwendung.

`project/sims4-translate/data/Deutsch_Master.dct`, die DLC-Zuordnung und die Sprachregeln stammen aus dem vorhandenen Projektbestand. Für diese Daten ist keine gesonderte Lizenzzuordnung dokumentiert. Daraus wird keine weitergehende Nutzungsfreigabe abgeleitet. Eine eigene Projektlizenz ist noch offen.

Die optionalen Online-Dienste Google und Groq sind externe Dienste; deren Bedingungen und Verfügbarkeit richten sich nach den jeweiligen Anbietern. Es werden keine persönlichen Zugangsdaten mitgeliefert.

Die-Sims-4-Produktnamen und Dateiformate gehören ihren jeweiligen Rechteinhabern. Dieses Projekt ist nicht mit Electronic Arts oder Maxis verbunden. Das eigene Übersetzungslogo liegt einschließlich Original unter `project/sims4-translate/assets/`.
