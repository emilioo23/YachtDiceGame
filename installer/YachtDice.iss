; Instalador del cliente de Yacht Dice Multiplayer (Inno Setup 6).
; Se instala en %LOCALAPPDATA%\YachtDice, sin permisos de administrador, y pregunta la IP del servidor.

#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\Client\YachtDice\bin\Release"
#endif

[Setup]
AppId={{6F1C2B7E-4D3A-4E58-9B0D-7A52C1E8F3A4}
AppName=Yacht Dice Multiplayer
AppVersion={#AppVersion}
AppPublisher=Equipo 1 - Universidad Veracruzana
DefaultDirName={localappdata}\YachtDice
DefaultGroupName=Yacht Dice
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=Output
OutputBaseFilename=YachtDiceSetup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\YachtDice.exe

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "Crear un acceso directo en el escritorio"; GroupDescription: "Accesos directos:"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Excludes: "*.pdb,*.xml,logs\*,ServerSettings.config"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Yacht Dice"; Filename: "{app}\YachtDice.exe"
Name: "{autodesktop}\Yacht Dice"; Filename: "{app}\YachtDice.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\YachtDice.exe"; Description: "Abrir Yacht Dice"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}\logs"
Type: files; Name: "{app}\ServerSettings.config"

[Code]
const
  DefaultServerIp = '127.0.0.1';

var
  ServerPage: TInputQueryWizardPage;

function ReadServerIpParameter: String;
var
  I: Integer;
  Parameter: String;
begin
  Result := '';
  for I := 1 to ParamCount do
  begin
    Parameter := ParamStr(I);
    if Pos('/ServerIp=', Parameter) = 1 then
    begin
      Result := Copy(Parameter, Length('/ServerIp=') + 1, MaxInt);
    end;
  end;
end;

procedure InitializeWizard;
var
  ServerIp: String;
begin
  ServerPage := CreateInputQueryPage(wpSelectDir, 'Servidor del juego',
    'Direccion de la computadora donde corre el servidor',
    'Escribe la IP (o el nombre) de la computadora que tiene encendido el servidor de Yacht Dice. ' +
    'Si el servidor esta en esta misma computadora, deja 127.0.0.1.');
  ServerPage.Add('IP del servidor:', False);

  ServerIp := ReadServerIpParameter;
  if ServerIp = '' then
  begin
    ServerIp := DefaultServerIp;
  end;

  ServerPage.Values[0] := ServerIp;
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var
  ServerIp: String;
begin
  Result := True;

  if CurPageID = ServerPage.ID then
  begin
    ServerIp := Trim(ServerPage.Values[0]);

    if (ServerIp = '') or (Pos(' ', ServerIp) > 0) or (Pos('/', ServerIp) > 0) or (Pos(':', ServerIp) > 0) then
    begin
      MsgBox('Escribe solo la IP o el nombre del servidor, sin espacios, diagonales ni puerto.', mbError, MB_OK);
      Result := False;
    end;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Settings: String;
begin
  if CurStep = ssPostInstall then
  begin
    Settings := '<?xml version="1.0" encoding="utf-8"?>' + #13#10 +
      '<appSettings>' + #13#10 +
      '  <add key="ServerIp" value="' + Trim(ServerPage.Values[0]) + '" />' + #13#10 +
      '</appSettings>' + #13#10;

    SaveStringToFile(ExpandConstant('{app}\ServerSettings.config'), Settings, False);
  end;
end;
