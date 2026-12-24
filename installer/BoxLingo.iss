; 框译（BoxLingo）安装脚本 —— Inno Setup 6
; 用法：先执行 README 中的发布命令生成 publish/win-x64/BoxLingo.exe，再运行：
;   iscc installer\BoxLingo.iss

#define MyAppName "框译（BoxLingo）"
#define MyAppVersion "0.2.0"
#define MyAppPublisher "Congratu1ate"
#define MyAppExeName "BoxLingo.exe"

[Setup]
AppId={{8A3D1E6B-2C4F-4E9A-B7D5-1F0C3E2A9B8D}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\BoxLingo
DefaultGroupName={#MyAppName}
OutputBaseFilename=BoxLingo-Setup-{#MyAppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\src\BoxLingo\Assets\BoxLingo.ico
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\{#MyAppExeName}

[Files]
Source: "..\publish\win-x64\BoxLingo.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "立即运行 框译"; Flags: nowait postinstall skipifsilent
