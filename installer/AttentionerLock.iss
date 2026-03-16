#ifndef MyRootDir
  #define MyRootDir "."
#endif

#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif

#ifndef MyBuildStamp
  #define MyBuildStamp GetDateTimeString('yyyymmddhhnnss', '', '')
#endif

#ifndef MyOutputDir
  #define MyOutputDir AddBackslash(MyRootDir) + "release"
#endif

#define MyAppName "AttentionerLock"
#define MyAppPublisher "Attentioner"
#define MyAppExeName "AttentionerLock.exe"

[Setup]
AppId={{8D33E8CB-CE3A-4C25-8DF9-8E2E3F29D20C}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
LicenseFile=
OutputDir={#MyOutputDir}
OutputBaseFilename=AttentionerLock-{#MyAppVersion}-setup-{#MyBuildStamp}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
SetupIconFile={#MyRootDir}\assets\app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin

[Languages]
#ifexist "compiler:Languages\ChineseSimplified.isl"
Name: "chinesesimp"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"
#endif
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#MyRootDir}\dist\AttentionerLock.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#MyRootDir}\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#MyRootDir}\Run-AttentionerLock.bat"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
