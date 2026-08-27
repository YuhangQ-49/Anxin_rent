[Setup]
AppId={{6A2C6B55-4DA2-4D1C-B529-EE278A837AC1}
AppName=安心收租
AppVersion=1.0.0
AppPublisher=安心收租
DefaultDirName={autopf}\安心收租
DefaultGroupName=安心收租
OutputDir=..\artifacts\installer
OutputBaseFilename=安心收租-安装程序-1.0.0-win-x64
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayName=安心收租
CloseApplications=yes
RestartApplications=no
SetupLogging=yes

[Languages]
Name: "chinesesimp"; MessagesFile: "ChineseSimplified.isl"

[Files]
Source: "..\artifacts\publish\win-x64\安心收租.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\安心收租"; Filename: "{app}\安心收租.exe"
Name: "{autodesktop}\安心收租"; Filename: "{app}\安心收租.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "在桌面创建快捷方式"; GroupDescription: "快捷方式："; Flags: unchecked

[Run]
Filename: "{app}\安心收租.exe"; Description: "打开安心收租"; Flags: nowait postinstall skipifsilent
