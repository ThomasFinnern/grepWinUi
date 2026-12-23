; Inno Setup script for grepWinUi. Build it with build\create_install.bat (it publishes the program first).
; Installs for the current user only: no admin rights. The version comes from the published exe (GrepWinUi.App.csproj).

#define AppExe "grepWinUi.exe"
#define PublishDir "..\artifacts\publish"
#define Major
#define Minor
#define Patch
#define Rev
#expr GetVersionComponents(PublishDir + "\" + AppExe, Major, Minor, Patch, Rev)
; The fourth digit (steps) is left out when it is 0: 0.2.0, 0.2.0.1
#define AppVer Str(Major) + "." + Str(Minor) + "." + Str(Patch) + (Rev > 0 ? "." + Str(Rev) : "")

[Setup]
; Never change AppId: a newer setup finds the installed version by it.
AppId={{7C0B6B0E-52C4-4E0B-9B0B-3D2A8F6E41D7}
AppName=grepWinUi
AppVersion={#AppVer}
AppPublisher=ThomasFinnern
AppPublisherURL=https://github.com/ThomasFinnern/grepWinUi
VersionInfoVersion={#AppVer}
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\grepWinUi
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.14393
SetupIconFile=..\src\GrepWinUi.App\Resources\grepWinUi.ico
UninstallDisplayIcon={app}\{#AppExe}
OutputDir=..\artifacts\installer
OutputBaseFilename=grepWinUi-{#AppVer}-setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern

[Tasks]
Name: desktopicon; Description: "Create a desktop icon"; Flags: unchecked
Name: explorer; Description: "Add ""Search with grepWinUi"" to the right-click menu of folders"

[InstallDelete]
; Program file of the versions up to 0.3.0.4
Type: files; Name: "{app}\GrepWinUi.App.exe"
Type: files; Name: "{app}\GrepWinUi.App.dll"
Type: files; Name: "{app}\GrepWinUi.App.deps.json"
Type: files; Name: "{app}\GrepWinUi.App.runtimeconfig.json"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\grepWinUi"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\grepWinUi"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
; Right click on a folder, and on the empty area inside an open folder. "\." behind the folder: a drive root ("d:\") would
; else end with \" and break the quotes. The program reads a word that is a folder as folder to search.
#define ShellKey(str Where) "Software\Classes\Directory\" + Where + "shell\grepWinUi"
#sub AddEntry
Root: HKCU; Subkey: "{#ShellKey(Where)}"; ValueType: string; ValueData: "Search with grepWinUi"; Flags: uninsdeletekey; Tasks: explorer
Root: HKCU; Subkey: "{#ShellKey(Where)}"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\{#AppExe}"""; Tasks: explorer
Root: HKCU; Subkey: "{#ShellKey(Where)}\command"; ValueType: string; ValueData: """{app}\{#AppExe}"" ""%V\."""; Tasks: explorer
; A newer setup without the tick removes the entry
Root: HKCU; Subkey: "{#ShellKey(Where)}"; Flags: deletekey dontcreatekey; Tasks: not explorer
#endsub
#define Where ""
#expr AddEntry
#define Where "Background\"
#expr AddEntry

[Run]
Filename: "{app}\{#AppExe}"; Description: "Start grepWinUi"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Only the WebView2 cache. The user's settings in %AppData%\GrepWinUi stay.
Type: filesandordirs; Name: "{localappdata}\GrepWinUi\WebView2"
Type: dirifempty; Name: "{localappdata}\GrepWinUi"

[Code]
const
  WebView2Key = 'Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';
  WebView2Url = 'https://go.microsoft.com/fwlink/p/?LinkId=2124703';

{ Installed for all users or for this user: a version ("pv") that is not 0.0.0.0 }
function HasWebView2: Boolean;
var
  Version: String;
begin
  Result := (RegQueryStringValue(HKLM32, 'SOFTWARE\' + WebView2Key, 'pv', Version)
      and (Version <> '') and (Version <> '0.0.0.0'))
    or (RegQueryStringValue(HKCU, 'Software\' + WebView2Key, 'pv', Version)
      and (Version <> '') and (Version <> '0.0.0.0'));
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ErrorCode: Integer;
begin
  if (CurStep = ssPostInstall) and not HasWebView2 then
    if SuppressibleMsgBox('grepWinUi shows its results with the Microsoft WebView2 Runtime, which is missing on this PC.'
        + #13#10#13#10 + 'Download it from Microsoft now?' + #13#10 + WebView2Url, mbInformation, MB_YESNO, IDNO) = IDYES then
      ShellExec('open', WebView2Url, '', '', SW_SHOWNORMAL, ewNoWait, ErrorCode);
end;
