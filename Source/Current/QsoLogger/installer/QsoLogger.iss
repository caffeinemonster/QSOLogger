; Installs for the current user, so testers need no administrator rights.
; The log in Documents\QsoLogger is never touched by install or uninstall.
[Setup]
AppId={{7C1B6B5E-6E0A-4D53-9C55-2F4E0A9D2B11}
AppName=QSO Logger
AppVersion=0.2.32
DefaultDirName={autopf}\QsoLogger
DefaultGroupName=QSO Logger
PrivilegesRequired=lowest
OutputBaseFilename=QsoLogger-Setup-0.2.32
SetupIconFile=..\assets\app.ico
UninstallDisplayIcon={app}\QsoLogger.App.exe
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64

[Tasks]
Name: desktopicon; Description: "Create a desktop shortcut"

[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{group}\QSO Logger"; Filename: "{app}\QsoLogger.App.exe"
Name: "{autodesktop}\QSO Logger"; Filename: "{app}\QsoLogger.App.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\QsoLogger.App.exe"; Description: "Start QSO Logger"; Flags: nowait postinstall skipifsilent
