#define AppName "Codex 缓存监视器 · 银紫龙娘"
#define Version "1.1.1"
[Setup]
AppId={{788DD7A1-4AFD-4EB5-AD5F-BF578BFA9E4F}
AppName={#AppName}
AppVersion={#Version}
VersionInfoVersion={#Version}.0
DefaultDirName={localappdata}\Programs\CacheMeter-Dragon
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
DisableDirPage=no
AllowNoIcons=yes
SetupIconFile=dragon.ico
UninstallDisplayIcon={app}\CacheMeter-Dragon.exe
WizardStyle=modern
OutputDir=dist
OutputBaseFilename=CacheMeter-Dragon-Setup-v{#Version}
Compression=lzma2
SolidCompression=yes
MinVersion=10.0
RestartApplications=no
[Languages]
Name: "chinesesimp"; MessagesFile: "ChineseSimplified.isl"
[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"; Flags: unchecked
[Files]
Source: "dist\CacheMeter-Dragon-v{#Version}.exe"; DestDir: "{app}"; DestName: "CacheMeter-Dragon.exe"; Flags: ignoreversion
[Icons]
Name: "{userprograms}\{#AppName}"; Filename: "{app}\CacheMeter-Dragon.exe"
Name: "{userdesktop}\{#AppName}"; Filename: "{app}\CacheMeter-Dragon.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\CacheMeter-Dragon.exe"; Description: "启动{#AppName}"; Flags: nowait postinstall skipifsilent
