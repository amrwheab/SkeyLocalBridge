[Setup]
AppName=POS Service
AppVersion=1.0
AppPublisher=Ultimate Solutions

DefaultDirName={autopf}\POSService
DefaultGroupName=SaaS Local Bridge

OutputBaseFilename=POSService-Setup

Compression=lzma
SolidCompression=yes

PrivilegesRequired=admin
WizardStyle=modern

; Branding (files sit next to this .iss)
SetupIconFile=POSService.ico
UninstallDisplayIcon={app}\SaaSLocalBridge.exe
WizardSmallImageFile=WizardSmall.bmp

ArchitecturesInstallIn64BitMode=x64compatible

VersionInfoCompany=Ultimate Solutions
VersionInfoDescription=POS Service Setup
VersionInfoVersion=1.0.0.0
VersionInfoProductName=POS Service
VersionInfoProductVersion=1.0.0.0
VersionInfoCopyright=Copyright (C) Ultimate Solutions

; ---------------------------------------------------------------------------
; CODE SIGNING
; Define "possign" in the IDE (Tools > Configure Sign Tools) or on the command line:
;   ISCC.exe /S"possign=$qC:\Program Files (x86)\Windows Kits\10\bin\10.0.22621.0\x64\signtool.exe$q sign /fd sha256 /tr http://timestamp.digicert.com /td sha256 /n $qUltimate Solutions$q $f" POSService-Setup.iss
; Until you have a code-signing certificate, comment out the next two lines
; and remove the "sign" flag from [Files], otherwise compiling will fail.
; ---------------------------------------------------------------------------
   ;SignTool=possign
   ;SignedUninstaller=yes

[Files]
; Build first from the project root:
;   dotnet publish -c Release -r win-x64 -o publish
Source: "E:\SaaSLocalBridge\bin\Release\net8.0-windows\win-x64\publish\SaaSLocalBridge.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "E:\SaaSLocalBridge\bin\Release\net8.0-windows\win-x64\publish\SaaSLocalBridge.dll"; DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist
Source: "E:\SaaSLocalBridge\bin\Release\net8.0-windows\win-x64\publish\*"; Excludes: "SaaSLocalBridge.exe,SaaSLocalBridge.dll,*.pfx,*.cer"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Dirs]
Name: "{app}\EcrApp\x64\Invoices"

[Registry]
; Chrome 145+: loopback-specific allowlist
Root: HKLM64; Subkey: "SOFTWARE\Policies\Google\Chrome\LoopbackNetworkAllowedForUrls"; ValueType: string; ValueName: "1"; ValueData: "https://*"; Flags: uninsdeletevalue uninsdeletekeyifempty
Root: HKLM32; Subkey: "SOFTWARE\Policies\Google\Chrome\LoopbackNetworkAllowedForUrls"; ValueType: string; ValueName: "1"; ValueData: "https://*"; Flags: uninsdeletevalue uninsdeletekeyifempty

; Chrome 142-144 / current Edge: combined local-network access allowlist
Root: HKLM64; Subkey: "SOFTWARE\Policies\Google\Chrome\LocalNetworkAccessAllowedForUrls"; ValueType: string; ValueName: "1"; ValueData: "https://*"; Flags: uninsdeletevalue uninsdeletekeyifempty
Root: HKLM32; Subkey: "SOFTWARE\Policies\Google\Chrome\LocalNetworkAccessAllowedForUrls"; ValueType: string; ValueName: "1"; ValueData: "https://*"; Flags: uninsdeletevalue uninsdeletekeyifempty

Root: HKLM64; Subkey: "SOFTWARE\Policies\Microsoft\Edge\LoopbackNetworkAllowedForUrls"; ValueType: string; ValueName: "1"; ValueData: "https://*"; Flags: uninsdeletevalue uninsdeletekeyifempty
Root: HKLM32; Subkey: "SOFTWARE\Policies\Microsoft\Edge\LoopbackNetworkAllowedForUrls"; ValueType: string; ValueName: "1"; ValueData: "https://*"; Flags: uninsdeletevalue uninsdeletekeyifempty

Root: HKLM64; Subkey: "SOFTWARE\Policies\Microsoft\Edge\LocalNetworkAccessAllowedForUrls"; ValueType: string; ValueName: "1"; ValueData: "https://*"; Flags: uninsdeletevalue uninsdeletekeyifempty
Root: HKLM32; Subkey: "SOFTWARE\Policies\Microsoft\Edge\LocalNetworkAccessAllowedForUrls"; ValueType: string; ValueName: "1"; ValueData: "https://*"; Flags: uninsdeletevalue uninsdeletekeyifempty

[Code]
const
  ServiceName = 'SaaSLocalBridgeService';
  CertFriendlyName = 'SaaS Local Bridge localhost';

function GetServiceQueryText(): String;
var
  TmpFile: String;
  ResultCode: Integer;
  Output: AnsiString;
begin
  Result := '';
  TmpFile := ExpandConstant('{tmp}\sc-query.txt');
  if FileExists(TmpFile) then
    DeleteFile(TmpFile);

  Exec(
    ExpandConstant('{cmd}'),
    '/c sc.exe query ' + ServiceName + ' > "' + TmpFile + '" 2>&1',
    '',
    SW_HIDE,
    ewWaitUntilTerminated,
    ResultCode);

  if LoadStringFromFile(TmpFile, Output) then
    Result := Output;
end;

function ServiceExists(): Boolean;
var
  ResultCode: Integer;
begin
  Exec(
    ExpandConstant('{sys}\sc.exe'),
    'query ' + ServiceName,
    '',
    SW_HIDE,
    ewWaitUntilTerminated,
    ResultCode);
  Result := ResultCode = 0;
end;

function WaitForServiceToken(const Token: String; TimeoutMs: Integer): Boolean;
var
  Elapsed: Integer;
begin
  Elapsed := 0;
  Result := False;
  while Elapsed <= TimeoutMs do
  begin
    if not ServiceExists() then
    begin
      Result := CompareText(Token, 'STOPPED') = 0;
      Exit;
    end;

    if Pos(Token, GetServiceQueryText()) > 0 then
    begin
      Result := True;
      Exit;
    end;

    Sleep(500);
    Elapsed := Elapsed + 500;
  end;
end;

procedure StopExistingService();
var
  ResultCode: Integer;
begin
  if not ServiceExists() then
    Exit;

  Exec(
    ExpandConstant('{sys}\sc.exe'),
    'stop ' + ServiceName,
    '',
    SW_HIDE,
    ewWaitUntilTerminated,
    ResultCode);

  WaitForServiceToken('STOPPED', 30000);
end;

function RunPowerShellScript(const Script: String): Boolean;
var
  ScriptPath: String;
  ResultCode: Integer;
begin
  Result := False;
  ScriptPath := ExpandConstant('{tmp}\pos-bridge-setup.ps1');
  if FileExists(ScriptPath) then
    DeleteFile(ScriptPath);

  if not SaveStringToFile(ScriptPath, Script, False) then
    Exit;

  Result :=
    Exec(
      ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'),
      '-NoProfile -ExecutionPolicy Bypass -File "' + ScriptPath + '"',
      '',
      SW_HIDE,
      ewWaitUntilTerminated,
      ResultCode) and (ResultCode = 0);
end;

function InstallLocalCertificate(): Boolean;
var
  AppPath, PfxPath, CerPath, Script: String;
begin
  Result := False;
  AppPath := ExpandConstant('{app}');
  PfxPath := AddBackslash(AppPath) + 'localhost.pfx';
  CerPath := AddBackslash(AppPath) + 'localhost.cer';

  Script :=
    '$ErrorActionPreference = ''Stop''' + #13#10 +
    '$friendlyName = ''' + CertFriendlyName + '''' + #13#10 +
    '$pfxPath = ''' + PfxPath + '''' + #13#10 +
    '$cerPath = ''' + CerPath + '''' + #13#10 +
    'Get-ChildItem Cert:\LocalMachine\My, Cert:\LocalMachine\Root -ErrorAction SilentlyContinue | ' +
    'Where-Object { $_.FriendlyName -eq $friendlyName } | Remove-Item -Force' + #13#10 +
    '$pfxPassword = ConvertTo-SecureString ''123456'' -AsPlainText -Force' + #13#10 +
    '$cert = New-SelfSignedCertificate ' +
    '-Type SSLServerAuthentication ' +
    '-Subject ''CN=localhost'' ' +
    '-TextExtension @(''2.5.29.17={text}DNS=localhost&IPAddress=127.0.0.1'', ''2.5.29.19={critical}{text}ca=false'') ' +
    '-CertStoreLocation ''Cert:\LocalMachine\My'' ' +
    '-KeyAlgorithm RSA ' +
    '-KeyLength 2048 ' +
    '-HashAlgorithm SHA256 ' +
    '-KeyExportPolicy Exportable ' +
    '-NotAfter (Get-Date).AddYears(5) ' +
    '-FriendlyName $friendlyName' + #13#10 +
    'Export-PfxCertificate -Cert $cert -FilePath $pfxPath -Password $pfxPassword -Force | Out-Null' + #13#10 +
    'Export-Certificate -Cert $cert -FilePath $cerPath -Type CERT -Force | Out-Null' + #13#10 +
    'Import-Certificate -FilePath $cerPath -CertStoreLocation ''Cert:\LocalMachine\Root'' | Out-Null' + #13#10 +
    // Lock the private key file to SYSTEM + Administrators only.
    '& icacls.exe $pfxPath /inheritance:r /grant:r ''*S-1-5-18:F'' ''*S-1-5-32-544:F'' | Out-Null' + #13#10 +
    'if ($LASTEXITCODE -ne 0) { exit 1 }';

  Result := RunPowerShellScript(Script);

  if not Result then
    MsgBox('Failed to install localhost HTTPS certificate.', mbError, MB_OK);
end;

function RemoveInstallerCertificates(): Boolean;
var
  Script: String;
begin
  Script :=
    '$ErrorActionPreference = ''Continue''' + #13#10 +
    '$friendlyName = ''' + CertFriendlyName + '''' + #13#10 +
    'Get-ChildItem Cert:\LocalMachine\My, Cert:\LocalMachine\Root -ErrorAction SilentlyContinue | ' +
    'Where-Object { $_.FriendlyName -eq $friendlyName } | Remove-Item -Force';

  Result := RunPowerShellScript(Script);
end;

function InstallAndStartService(): Boolean;
var
  ResultCode: Integer;
  AppExePath: String;
  Params: String;
begin
  Result := False;
  AppExePath := ExpandConstant('{app}\SaaSLocalBridge.exe');

  if not FileExists(AppExePath) then
  begin
    MsgBox('Application executable was not found:'#13#10 + AppExePath, mbError, MB_OK);
    Exit;
  end;

  if not ServiceExists() then
    Params :=
      'create ' + ServiceName +
      ' binPath= "' + AppExePath + '"' +
      ' type= own start= auto obj= LocalSystem DisplayName= "POS Service"'
  else
    Params :=
      'config ' + ServiceName +
      ' binPath= "' + AppExePath + '"' +
      ' type= own start= auto obj= LocalSystem DisplayName= "POS Service"';

  if not Exec(ExpandConstant('{sys}\sc.exe'), Params, '', SW_HIDE, ewWaitUntilTerminated, ResultCode)
     or (ResultCode <> 0) then
  begin
    MsgBox('Failed to create or update the Windows service.', mbError, MB_OK);
    Exit;
  end;

  Exec(
    ExpandConstant('{sys}\sc.exe'),
    'description ' + ServiceName + ' "Ultimate Solutions POS local bridge (printing and ECR)."',
    '',
    SW_HIDE,
    ewWaitUntilTerminated,
    ResultCode);

  Exec(
    ExpandConstant('{sys}\sc.exe'),
    'failure ' + ServiceName + ' reset= 86400 actions= restart/5000/restart/10000/restart/30000',
    '',
    SW_HIDE,
    ewWaitUntilTerminated,
    ResultCode);

  Exec(
    ExpandConstant('{sys}\sc.exe'),
    'config spooler start= auto',
    '',
    SW_HIDE,
    ewWaitUntilTerminated,
    ResultCode);

  Exec(
    ExpandConstant('{sys}\sc.exe'),
    'start spooler',
    '',
    SW_HIDE,
    ewWaitUntilTerminated,
    ResultCode);

  Exec(
    ExpandConstant('{sys}\sc.exe'),
    'start ' + ServiceName,
    '',
    SW_HIDE,
    ewWaitUntilTerminated,
    ResultCode);

  if not WaitForServiceToken('RUNNING', 30000) then
  begin
    MsgBox(
      'The POS Service was installed but did not start.'#13#10 +
      'Check Event Viewer and that localhost.pfx exists in the install folder.',
      mbError,
      MB_OK);
    Exit;
  end;

  Result := True;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssInstall then
    StopExistingService()
  else if CurStep = ssPostInstall then
  begin
    if not InstallLocalCertificate() then
      Abort();

    if not InstallAndStartService() then
      Abort();

    MsgBox(
      'Fully quit Google Chrome and Microsoft Edge (all windows), then reopen them so localhost policies take effect.',
      mbInformation,
      MB_OK);
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  ResultCode: Integer;
begin
  if CurUninstallStep = usUninstall then
  begin
    StopExistingService();
    Exec(
      ExpandConstant('{sys}\sc.exe'),
      'delete ' + ServiceName,
      '',
      SW_HIDE,
      ewWaitUntilTerminated,
      ResultCode);
    RemoveInstallerCertificates();
  end;
end;