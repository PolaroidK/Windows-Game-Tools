#define AppName "AoE4-Cheats"
#ifndef AppVersion
  #error AppVersion muss beim Build übergeben werden
#endif
#define AppExe "AoE4-Cheats.exe"

[Setup]
AppId={{2E39461D-80B5-4C67-9A93-0CC9009E4F3B}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppName}
DefaultDirName={commonpf64}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
DisableDirPage=yes
UsePreviousAppDir=no
UsePreviousTasks=no
PrivilegesRequired=admin
; HKCU-Einträge dienen nur der Deinstallation des persönlichen Autostarts.
UsedUserAreasWarning=no
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=..\..\..\build\aoe-iv\delivery
OutputBaseFilename=AoE4-Cheats-Setup
SetupIconFile=Assets\App.ico
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\{#AppExe}
CloseApplications=yes
RestartApplications=no
AppMutex=Local\AoE4-Cheats

[Languages]
Name: "german"; MessagesFile: "compiler:Languages\German.isl"

[Tasks]
Name: "autostart"; Description: "Mit Windows im Infobereich starten"; Flags: unchecked

[Files]
Source: "..\..\..\build\aoe-iv\AoE4-Cheat-Tasten\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "BEDIENUNG.md"; DestDir: "{app}"; DestName: "README.md"; Flags: ignoreversion
Source: "Assets\App.png"; DestDir: "{app}\Assets"; Flags: ignoreversion

[Icons]
Name: "{commonprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; Parameters: "--show"; WorkingDir: "{app}"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "AoE4-Cheats"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "AoE4-Cheat-Tasten"; Flags: uninsdeletevalue

[Run]
; Autostart im Konto des angemeldeten Benutzers konfigurieren, auch bei anderen UAC-Zugangsdaten.
Filename: "{app}\{#AppExe}"; Parameters: "--configure-autostart"; Tasks: autostart; Flags: runasoriginaluser
Filename: "{app}\{#AppExe}"; Description: "{#AppName} im Infobereich starten"; Flags: nowait postinstall skipifsilent

; Persönliche Einstellungen und Logs im Benutzerprofil bleiben bei der Deinstallation erhalten.

[Code]
procedure InitializeWizard;
begin
  { Auch /DIR und frühere Benutzerinstallationen ändern den festen Programme-Pfad nicht. }
  WizardForm.DirEdit.Text := ExpandConstant('{commonpf64}\AoE4-Cheats');
end;
