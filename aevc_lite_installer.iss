#define MyAppName "Ærakon Voice Commander Lite"
#define MyAppVersion "1.1.5"
#define MyAppPublisher "Ærakon"
#define MyAppExeName "AEVC.App.exe"
#define MyAppIconPath "AEVC.App\Resources\aevc_icon.ico"
#define MyAppSafeName "Aerakon Voice Commander Lite"

[Setup]
AppId={{D1A3B8E1-C5C2-4E9A-8B6A-F8B9C1D2E3F4}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppSafeName}
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
OutputDir=InstallerOutput
OutputBaseFilename=AEVC_Lite_v1.1.5_Setup
SetupIconFile={#MyAppIconPath}
Compression=lzma
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
; Main Executables (excluding model folder)
Source: "AEVC.App\bin\Release\net9.0-windows10.0.19041.0\win-x64\publish\*"; DestDir: "{app}"; Excludes: "model\*,piper\*"; Flags: ignoreversion recursesubdirs

; Create the lite.flag file
Source: "AEVC.App\Resources\aevc_icon.ico"; DestDir: "{app}"; DestName: "lite.flag"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
