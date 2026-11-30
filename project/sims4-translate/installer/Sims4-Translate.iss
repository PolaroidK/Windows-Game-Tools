#ifndef AppVersion
  #error AppVersion muss beim Build übergeben werden
#endif
#ifndef PublishDir
 #define PublishDir "..\..\..\build\sims4-translate\installer-input"
#endif
[Setup]
AppId={code:GetAppId}
AppName=Sims4-Translate
AppVersion={#AppVersion}
AppPublisher=BerlinAlexK93
AppPublisherURL=https://github.com/PolaroidK
AppSupportURL=https://github.com/PolaroidK/Windows-Sims4-Translate/issues
DefaultDirName={localappdata}\Programs\Sims4-Translate
DefaultGroupName=Sims4-Translate
UsePreviousAppDir=no
UsePreviousLanguage=no
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19045
WizardStyle=modern dark polar includetitlebar
SetupIconFile=..\assets\sims4-translate.ico
UninstallDisplayIcon={app}\Sims4-Translate.exe
UninstallDisplayName=Sims4-Translate
OutputDir=..\..\..\build\sims4-translate\delivery
OutputBaseFilename=Sims4-Translate-Setup-{#AppVersion}
VersionInfoVersion={#AppVersion}.0.0
VersionInfoProductName=Sims4-Translate
VersionInfoDescription=Sims4-Translate Setup
Compression=lzma2
SolidCompression=yes
CloseApplications=yes
CloseApplicationsFilter=Sims4-Translate.exe,Sims4Uebersetzer.exe
RestartApplications=no
[Languages]
Name: "german"; MessagesFile: "compiler:Languages\German.isl"
[Tasks]
Name: "desktopicon"; Description: "Desktop-Verknüpfung erstellen"; Flags: unchecked
[Files]
Source: "{#PublishDir}\Sims4-Translate.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\licenses\dotnet-LICENSE.txt"; DestDir: "{app}\Lizenzen"; Flags: ignoreversion
Source: "..\licenses\dotnet-ThirdPartyNotices.txt"; DestDir: "{app}\Lizenzen"; Flags: ignoreversion
Source: "..\licenses\windowsdesktop-LICENSE.txt"; DestDir: "{app}\Lizenzen"; Flags: ignoreversion
[Icons]
Name: "{autoprograms}\Sims4-Translate"; Filename: "{app}\Sims4-Translate.exe"; Check: NotTest
Name: "{autodesktop}\Sims4-Translate"; Filename: "{app}\Sims4-Translate.exe"; Tasks: desktopicon; Check: NotTest
[Run]
Filename: "{app}\Sims4-Translate.exe"; Description: "Sims4-Translate starten"; Flags: nowait postinstall skipifsilent
[Code]
function GetAppId(Param: String): String;
var
  Id: String;
  I: Integer;
begin
  Result := '{065D6BCA-5FF6-4C20-A9F8-946BEF2FF126}';
  if ExpandConstant('{param:SMTEST|0}') = '1' then
  begin
    Id := ExpandConstant('{param:SMTESTID|}');
    if Length(Id) <> 32 then
      RaiseException('Testinstallation benötigt eine eindeutige Testkennung.');
    for I := 1 to Length(Id) do
      if Pos(Id[I], '0123456789abcdef') = 0 then
        RaiseException('Ungültige Testkennung.');
    Result := 'Sims4Translate-Test-' + Id;
  end;
end;

function NotTest: Boolean;
begin
  Result := ExpandConstant('{param:SMTEST|0}') <> '1';
end;
