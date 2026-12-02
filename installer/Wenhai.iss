; Build with: ISCC.exe Wenhai.iss
; Payload: self-contained publish output in payload\
; Runtime: Windows App SDK 1.8.260921001 MSIX files in Runtime\

#define MyAppName "Wenhai"
#define MyAppVersion "1.0.0"

[Setup]
AppId={{6B4C6A7E-7F9E-4E1D-9A0B-6C3F82D15E11}}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName=Wenhai {#MyAppVersion}
DefaultDirName={localappdata}\Programs\Wenhai
DefaultGroupName=Wenhai
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
OutputDir=..\installer-output
OutputBaseFilename=Wenhai-Setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\Wenhai.exe
CloseApplications=yes

[Languages]
Name: english; MessagesFile: compiler:Default.isl

[Tasks]
Name: "runtime"; Description: "Install Windows App SDK 1.8 runtime if it is missing"
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked

[Files]
Source: "payload\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "Install-Runtime.ps1"; DestDir: "{app}"; Flags: ignoreversion
Source: "Runtime\*"; DestDir: "{app}\Runtime"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Wenhai"; Filename: "{app}\Wenhai.exe"; Comment: "Wenhai Chinese learning app"
Name: "{autodesktop}\Wenhai"; Filename: "{app}\Wenhai.exe"; Tasks: desktopicon

[Run]
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -File ""{app}\Install-Runtime.ps1"" -MsixDir ""{app}\Runtime"" -LogDir ""{app}"""; Tasks: runtime; Flags: runhidden waituntilterminated
Filename: "{app}\Wenhai.exe"; Description: "Launch Wenhai now"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}\Runtime"
