#define MyAppName "Impresión por lotes"
#define MyAppVersion "1.0.2"
#define MyAppExeName "ImpresionLotes.exe"

[Setup]
AppId={{D74732D8-032D-4D0A-9E94-8A94F1D5631D}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
DefaultDirName={localappdata}\Programs\Impresión por lotes
DefaultGroupName={#MyAppName}
OutputDir=artifacts\installer
OutputBaseFilename=ImpresionLotes-Setup-{#MyAppVersion}
SetupIconFile=Impresora_stack.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
PrivilegesRequired=lowest

[Tasks]
Name: "desktopicon"; Description: "Crear un acceso directo en el escritorio"; GroupDescription: "Accesos directos:";

[Files]
Source: "artifacts\publish\win-x64\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Iniciar {#MyAppName}"; WorkingDir: "{app}"; Flags: postinstall skipifsilent