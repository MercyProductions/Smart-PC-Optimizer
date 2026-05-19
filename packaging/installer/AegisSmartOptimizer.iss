#define MyAppName "Aegis Desktop Platform"
#define MyAppVersion "0.12.0"
#define MyAppPublisher "Aegis"
#define MyAppExeName "Aegis.Launcher.exe"

[Setup]
AppId={{8D018BC1-2CD2-4CE2-8796-12C555A04C27}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\Aegis\Desktop Platform
DefaultGroupName=Aegis
OutputBaseFilename=AegisSmartOptimizerSetup-{#MyAppVersion}
Compression=lzma
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest

[Files]
Source: "..\..\publish\launcher-win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\..\publish\win-x64\*"; DestDir: "{app}\Modules\SmartPCOptimizer"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\..\publish\service-win-x64\*"; DestDir: "{app}\Service"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional icons:"

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent
