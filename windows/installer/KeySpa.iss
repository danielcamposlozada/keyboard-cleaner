; Instalador de KeySpa para Windows (Inno Setup 6).
; Se instala solo para el usuario actual, sin pedir permisos de administrador.
; Lo compila windows/scripts/build.ps1:  ISCC /DMyAppVersion=1.3.0 /DRoot=<repo> KeySpa.iss

#ifndef MyAppVersion
  #define MyAppVersion "0.0.0"
#endif
#ifndef Root
  #define Root "..\.."
#endif

[Setup]
AppId={{6B1E5C2A-3F8D-4E7B-9A51-0C4D2E8F7A13}
AppName=KeySpa
AppVersion={#MyAppVersion}
AppVerName=KeySpa {#MyAppVersion}
AppPublisher=Daniel Campos
AppPublisherURL=https://noamdan.com/keyspa
AppSupportURL=https://github.com/danielcamposlozada/keyspa/issues
AppUpdatesURL=https://github.com/danielcamposlozada/keyspa/releases/latest
DefaultDirName={localappdata}\Programs\KeySpa
DisableProgramGroupPage=yes
DisableDirPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#Root}\dist
OutputBaseFilename=KeySpa-{#MyAppVersion}-setup
SetupIconFile={#Root}\windows\KeySpa\Assets\keyspa.ico
UninstallDisplayIcon={app}\KeySpa.exe
UninstallDisplayName=KeySpa
VersionInfoVersion={#MyAppVersion}
VersionInfoProductName=KeySpa
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
CloseApplications=no

[Languages]
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
es.AutostartTask=Abrir KeySpa al iniciar sesión
en.AutostartTask=Open KeySpa when I sign in
es.DesktopTask=Crear un acceso directo en el escritorio
en.DesktopTask=Create a desktop shortcut
es.Extra=Opciones:
en.Extra=Options:
es.RunNow=Abrir KeySpa ahora
en.RunNow=Open KeySpa now

[Tasks]
Name: "autostart"; Description: "{cm:AutostartTask}"; GroupDescription: "{cm:Extra}"; Flags: unchecked
Name: "desktopicon"; Description: "{cm:DesktopTask}"; GroupDescription: "{cm:Extra}"; Flags: unchecked

[Files]
Source: "{#Root}\dist\win-x64\KeySpa.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Root}\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "{#Root}\windows\KeySpa\Fonts\OFL-*.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\KeySpa"; Filename: "{app}\KeySpa.exe"; Comment: "Bloquea el teclado para limpiarlo"
Name: "{userdesktop}\KeySpa"; Filename: "{app}\KeySpa.exe"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "KeySpa"; ValueData: """{app}\KeySpa.exe"" --oculto"; Tasks: autostart

[Run]
Filename: "{app}\KeySpa.exe"; Description: "{cm:RunNow}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{userappdata}\KeySpa"

[Code]
// Cierra KeySpa si está abierto (antes de actualizar o desinstalar).
procedure CloseKeySpa();
var
  rc: Integer;
  exe: String;
begin
  exe := ExpandConstant('{app}\KeySpa.exe');
  if FileExists(exe) then
  begin
    Exec(exe, '--salir', '', SW_HIDE, ewWaitUntilTerminated, rc);
    Sleep(1000);
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  CloseKeySpa();
  Result := '';
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
  begin
    CloseKeySpa();
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'KeySpa');
  end;
end;
