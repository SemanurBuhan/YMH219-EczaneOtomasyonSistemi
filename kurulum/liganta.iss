#ifndef Surum
  #error Bu betik kurulum-uret.ps1 ile derlenir.
#endif

[Setup]
AppId={{6E0B2C57-3F1D-4B8E-9C64-2A7D5E1F8B30}
AppName=Liganta
AppVersion={#Surum}
AppVerName=Liganta {#Surum}
AppPublisher=Liganta
VersionInfoVersion={#Surum}
DefaultDirName={localappdata}\Programs\Liganta
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir={#Cikti}
OutputBaseFilename=Liganta-Kurulum-{#Surum}
SetupIconFile=..\Liganta.UI\Kaynaklar\liganta.ico
UninstallDisplayIcon={app}\Liganta.UI.exe
UninstallDisplayName=Liganta
WizardStyle=modern
Compression=lzma2/fast
SolidCompression=yes
LZMAUseSeparateProcess=yes
LZMANumBlockThreads=4
AppMutex=Liganta-Kurulu
CloseApplications=no

[Languages]
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"

[InstallDelete]
Type: filesandordirs; Name: "{app}\pgsql"

[Files]
Source: "{#Yayin}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs
Source: "{#Pgsql}\*"; DestDir: "{app}\pgsql"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{autoprograms}\Liganta"; Filename: "{app}\Liganta.UI.exe"
Name: "{autodesktop}\Liganta"; Filename: "{app}\Liganta.UI.exe"

[Run]
Filename: "{app}\Liganta.UI.exe"; Description: "Liganta'yı aç"; Flags: nowait postinstall skipifsilent

[Code]
function VeriKoku: String;
begin
  Result := ExpandConstant('{localappdata}\Liganta');
end;

procedure SunucuyuDurdur;
var
  Kod: Integer;
begin
  if FileExists(ExpandConstant('{app}\Liganta.UI.exe')) then
    Exec(ExpandConstant('{app}\Liganta.UI.exe'), '--sunucuyu-durdur', '', SW_HIDE, ewWaitUntilTerminated, Kod);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  SunucuyuDurdur;
  Result := '';
end;

procedure CurUninstallStepChanged(Adim: TUninstallStep);
begin
  if Adim = usUninstall then
    SunucuyuDurdur;
  if (Adim = usPostUninstall) and (not UninstallSilent) and DirExists(VeriKoku + '\veritabani') then
  begin
    if MsgBox('Eczane kayıtları bu bilgisayarda kalsın mı?' + #13#10#13#10 +
      'Evet: kayıtlar durur, Liganta yeniden kurulunca kaldığı yerden açılır.' + #13#10 +
      'Hayır: hastalar, satışlar ve stok dahil bütün kayıtlar kalıcı olarak silinir.',
      mbConfirmation, MB_YESNO or MB_DEFBUTTON1) = IDNO then
    begin
      DelTree(VeriKoku + '\veritabani', True, True, True);
      DeleteFile(VeriKoku + '\sirlar.dat');
    end;
  end;
end;
