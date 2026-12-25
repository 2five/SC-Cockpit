#define PublishDir "..\SC-Cockpit\bin\Release\net10.0-windows\win-x64\publish"
#define AppExe PublishDir + "\SC-Cockpit.exe"
#define AppVersion GetStringFileInfo(AppExe, "ProductVersion")
#if AppVersion == ""
  #error Publish the win-x64 Release build before compiling this installer.
#endif

[Setup]
AppId={{8F1CC09F-D913-478B-8934-128009F5CF42}
AppName=SC-Cockpit
AppVersion={#AppVersion}
AppPublisher=2five
SetupIconFile=..\SC-Cockpit\app.ico
DefaultDirName={localappdata}\Programs\SC-Cockpit
DefaultGroupName=SC-Cockpit
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\SC-Cockpit.exe
OutputDir=..\artifacts
OutputBaseFilename=SC-Cockpit-Setup-{#AppVersion}-win-x64
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"

[CustomMessages]
en.DesktopIcon=Create a desktop shortcut
de.DesktopIcon=Desktopverknüpfung erstellen
en.LaunchApp=Launch SC-Cockpit
de.LaunchApp=SC-Cockpit starten
en.RuntimeMissing=SC-Cockpit requires the .NET 10 Desktop Runtime for Windows x64.%n%nOpen Microsoft's download page? Select Desktop Runtime and download the Windows x64 installer.%n%nAfter installing it, return here and click Install again.
de.RuntimeMissing=SC-Cockpit benötigt die .NET 10 Desktop Runtime für Windows x64.%n%nMicrosofts Downloadseite öffnen? Wähle Desktop Runtime und lade den Windows-x64-Installer herunter.%n%nKehre nach der Installation hierher zurück und klicke erneut auf Installieren.
en.RuntimeMissingSilent=The .NET 10 Desktop Runtime for Windows x64 is required. Install it from https://dotnet.microsoft.com/download/dotnet/10.0 and run setup again.
de.RuntimeMissingSilent=Die .NET 10 Desktop Runtime für Windows x64 wird benötigt. Installiere sie von https://dotnet.microsoft.com/download/dotnet/10.0 und starte das Setup erneut.
en.BrowserError=The download page could not be opened. Please visit https://dotnet.microsoft.com/download/dotnet/10.0
de.BrowserError=Die Downloadseite konnte nicht geöffnet werden. Bitte öffne https://dotnet.microsoft.com/download/dotnet/10.0

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopIcon}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Excludes: "*.pdb,COPYING"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\SC-Cockpit"; Filename: "{app}\SC-Cockpit.exe"
Name: "{autodesktop}\SC-Cockpit"; Filename: "{app}\SC-Cockpit.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\SC-Cockpit.exe"; Description: "{cm:LaunchApp}"; Flags: nowait postinstall skipifsilent

[Code]
const
  RuntimeDownloadUrl = 'https://dotnet.microsoft.com/download/dotnet/10.0';

function DotNetRoot: String;
begin
  Result := GetEnv('DOTNET_ROOT_X64');
  if Result = '' then
	Result := GetEnv('DOTNET_ROOT');
  if Result = '' then
	if not RegQueryStringValue(HKLM32,
	  'SOFTWARE\dotnet\Setup\InstalledVersions\x64', 'InstallLocation', Result) then
	  Result := '';
  if Result = '' then
	Result := ExpandConstant('{commonpf64}\dotnet');
end;

function HasRuntime(const Root, Framework: String): Boolean;
var
  SearchPath, PatchText: String;
  Entry: TFindRec;
begin
  Result := False;
  SearchPath := AddBackslash(Root) + 'shared\' + Framework + '\';
  if FindFirst(SearchPath + '10.0.*', Entry) then
  try
	repeat
	  PatchText := Copy(Entry.Name, 6, Length(Entry.Name));
	  if ((Entry.Attributes and FILE_ATTRIBUTE_DIRECTORY) <> 0) and
		 (StrToIntDef(PatchText, -1) >= 0) and
		 FileExists(SearchPath + Entry.Name + '\' + Framework + '.deps.json') then
	  begin
		Result := True;
		Exit;
	  end;
	until not FindNext(Entry);
  finally
	FindClose(Entry);
  end;
end;

function RuntimeInstalled: Boolean;
var
  Root: String;
begin
  Root := DotNetRoot;
  Result := HasRuntime(Root, 'Microsoft.NETCore.App') and
			HasRuntime(Root, 'Microsoft.WindowsDesktop.App');
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var
  ErrorCode: Integer;
begin
  Result := True;
  if (CurPageID = wpReady) and not WizardSilent and not RuntimeInstalled then
  begin
	Result := False;
	if MsgBox(ExpandConstant('{cm:RuntimeMissing}'), mbConfirmation, MB_YESNO) = IDYES then
	  if not ShellExec('open', RuntimeDownloadUrl, '', '', SW_SHOWNORMAL, ewNoWait, ErrorCode) then
		MsgBox(ExpandConstant('{cm:BrowserError}'), mbError, MB_OK);
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if not RuntimeInstalled then
	Result := ExpandConstant('{cm:RuntimeMissingSilent}');
end;
