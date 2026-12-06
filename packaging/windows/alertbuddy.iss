; Inno Setup script. Build: iscc /DAppVersion=0.1.0 /DArch=x64 /DSourceDir=<publish dir> /DOutDir=<dir> alertbuddy.iss
; Arch is x64 or arm64. An arm64 installer runs only on Windows on Arm; an x64 one also runs there, under emulation.
#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef Arch
  #define Arch "x64"
#endif
#ifndef OutDir
  #define OutDir "."
#endif

[Setup]
AppId={{6F0B8F2E-3B0C-4A57-9C55-6D1A6E7D2C41}
AppName=Alert Buddy
AppVersion={#AppVersion}
AppPublisher=Majorsilence
DefaultDirName={autopf}\Alert Buddy
DefaultGroupName=Alert Buddy
UninstallDisplayIcon={app}\AlertBuddy.exe
OutputDir={#OutDir}
OutputBaseFilename=AlertBuddy-{#AppVersion}-win-{#Arch}-setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
PrivilegesRequiredOverridesAllowed=dialog
#if Arch == "arm64"
ArchitecturesAllowed=arm64
ArchitecturesInstallIn64BitMode=arm64
#else
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
#endif

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{group}\Alert Buddy"; Filename: "{app}\AlertBuddy.exe"
Name: "{autodesktop}\Alert Buddy"; Filename: "{app}\AlertBuddy.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked

[Run]
Filename: "{app}\AlertBuddy.exe"; Description: "Start Alert Buddy"; Flags: nowait postinstall skipifsilent
