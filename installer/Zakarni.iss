; Builds the Zakarni installer.
;   dotnet publish Zakarni.UI/Zakarni.UI.csproj -c Release -r win-x64 --self-contained -o <publish folder>
;   ISCC /DPublishDir=<publish folder> /DOutputDir=<output folder> installer\Zakarni.iss

#define MyAppName "Zakarni"
#define MyAppVersion "1.2.0"
#define MyAppExeName "Zakarni.UI.exe"
#ifndef PublishDir
  #define PublishDir "..\publish"
#endif
#ifndef OutputDir
  #define OutputDir "Output"
#endif

[Setup]
#ifdef TestCopy
AppId=ZakarniInstallerTest
PrivilegesRequired=lowest
#else
; The same id as 1.0.0 and 1.1.0, so this installs over them
AppId={{B3A7D6D1-8C2E-4A6F-9E12-1D4E8A9A1234}
#endif
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher=Omar
VersionInfoVersion={#MyAppVersion}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExeName}
OutputDir={#OutputDir}
OutputBaseFilename=Zakarni-Setup-{#MyAppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
MinVersion=10.0.17763
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
SetupIconFile=..\Assets\Zakarni.ico
; Zakarni keeps running in the tray, so an update has to close it
CloseApplications=force
RestartApplications=no
UsedUserAreasWarning=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "arabic"; MessagesFile: "compiler:Languages\Arabic.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "*.pdb"

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

#ifndef TestCopy
[Registry]
; The app adds this itself when "Start with Windows" is on; uninstalling takes it away
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "Zakarni"; Flags: dontcreatekey uninsdeletevalue

[UninstallRun]
Filename: "{sys}\taskkill.exe"; Parameters: "/F /IM {#MyAppExeName}"; Flags: runhidden; RunOnceId: "CloseZakarni"
#endif

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent
