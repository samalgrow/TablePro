; Algrow's build of TablePro for Windows: a per-user installer around the unpackaged Release publish.
; .github/workflows/algrow-windows.yml passes AppDir, OutDir and AppVersion.

[Setup]
AppId={{B2E7C3A1-7F4D-4C8E-9A51-3D2F6E8B1C09}
AppName=TablePro Algrow
AppVersion={#AppVersion}
AppPublisher=Algrow
DefaultDirName={localappdata}\Programs\TablePro Algrow
DisableProgramGroupPage=yes
DisableDirPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#OutDir}
OutputBaseFilename=TablePro-Algrow-Setup-x64
Compression=lzma2/max
SolidCompression=yes
SetupIconFile=..\src\TablePro.App\Assets\AppIcon.ico
UninstallDisplayIcon={app}\TablePro.exe
UninstallDisplayName=TablePro Algrow
WizardStyle=modern
CloseApplications=yes

[Tasks]
Name: desktopicon; Description: "Create a desktop shortcut"; Flags: unchecked

[Files]
Source: "{#AppDir}\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{userprograms}\TablePro Algrow"; Filename: "{app}\TablePro.exe"
Name: "{userdesktop}\TablePro Algrow"; Filename: "{app}\TablePro.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\TablePro.exe"; Description: "Open TablePro"; Flags: nowait postinstall skipifsilent
