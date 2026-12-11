; Tiny11Builder installer. Inno Setup 6.
; The release workflow builds this file. It passes SourceDir and AppVersion.
; SourceDir holds the extracted package folder from scripts\package.ps1.
#ifndef SourceDir
  #define SourceDir "..\artifacts\installer-stage\Tiny11Builder-0.3.1-win-x64"
#endif
#ifndef AppVersion
  #define AppVersion "0.3.1"
#endif

[Setup]
AppId={{8F2C1A44-3D6E-4B7A-9C1D-2E5F6A7B8C9D}
AppName=Tiny11Builder
AppVersion={#AppVersion}
AppPublisher=SeanShaffer88
DefaultDirName={localappdata}\Programs\Tiny11Builder
DefaultGroupName=Tiny11Builder
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\artifacts\release
OutputBaseFilename=Tiny11Builder-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayName=Tiny11Builder
UninstallDisplayIcon={app}\Tiny11Builder.exe

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Tiny11Builder"; Filename: "{app}\Tiny11Builder.exe"
Name: "{autodesktop}\Tiny11Builder"; Filename: "{app}\Tiny11Builder.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Tiny11Builder.exe"; Description: "Launch Tiny11Builder"; Flags: nowait postinstall skipifsilent
