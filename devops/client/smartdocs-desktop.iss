#ifndef DesktopVersion
  #error DesktopVersion is required.
#endif
#ifndef DesktopPayload
  #error DesktopPayload is required.
#endif
#ifndef DesktopOutput
  #error DesktopOutput is required.
#endif

[Setup]
AppId=Diginsight.SmartDocs.Desktop
AppName=SmartDocs Desktop
AppVersion={#DesktopVersion}
AppPublisher=Diginsight
SetupIconFile=smartdocs.ico
DefaultDirName={localappdata}\Programs\SmartDocs Desktop
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
MinVersion=10.0.22000
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#DesktopOutput}
OutputBaseFilename=SmartDocs-Desktop-{#DesktopVersion}-win-x64-Setup
ChangesAssociations=yes
WizardStyle=modern

[Files]
Source: "{#DesktopPayload}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "smartdocs.ico"; DestDir: "{app}"; Flags: ignoreversion

[Registry]
Root: HKCU; Subkey: "Software\Classes\Directory\shell\Diginsight.SmartDocs"; ValueType: string; ValueData: "Open in SmartDocs"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\Directory\shell\Diginsight.SmartDocs"; ValueName: "Icon"; ValueType: string; ValueData: "{app}\smartdocs.ico"
Root: HKCU; Subkey: "Software\Classes\Directory\shell\Diginsight.SmartDocs\command"; ValueType: string; ValueData: """{app}\Diginsight.SmartDocs.Web.exe"" --desktop ""%1"""
Root: HKCU; Subkey: "Software\Classes\.smartdocs-spaces"; ValueType: string; ValueData: "Diginsight.SmartDocs.Spaces"; Check: LegacyUnassociated
Root: HKCU; Subkey: "Software\Classes\.smartdocs-spaces\OpenWithProgids"; ValueType: string; ValueName: "Diginsight.SmartDocs.Spaces"; ValueData: ""; Flags: uninsdeletevalue uninsdeletekeyifempty
Root: HKCU; Subkey: "Software\Classes\.spaces\OpenWithProgids"; ValueType: string; ValueName: "Diginsight.SmartDocs.Spaces"; ValueData: ""; Flags: uninsdeletevalue uninsdeletekeyifempty
Root: HKCU; Subkey: "Software\Classes\Diginsight.SmartDocs.Spaces"; ValueType: string; ValueData: "SmartDocs Spaces"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\Diginsight.SmartDocs.Spaces\DefaultIcon"; ValueType: string; ValueData: "{app}\smartdocs.ico"
Root: HKCU; Subkey: "Software\Classes\Diginsight.SmartDocs.Spaces\shell\open"; ValueType: string; ValueData: "Open"
Root: HKCU; Subkey: "Software\Classes\Diginsight.SmartDocs.Spaces\shell\open"; ValueName: "Icon"; ValueType: string; ValueData: "{app}\smartdocs.ico"
Root: HKCU; Subkey: "Software\Classes\Diginsight.SmartDocs.Spaces\shell\open\command"; ValueType: string; ValueData: """{app}\Diginsight.SmartDocs.Web.exe"" --desktop ""%1"""
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\.spaces\shell\Diginsight.SmartDocs"; ValueType: string; ValueData: "Open in SmartDocs"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\.spaces\shell\Diginsight.SmartDocs"; ValueName: "Icon"; ValueType: string; ValueData: "{app}\smartdocs.ico"
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\.spaces\shell\Diginsight.SmartDocs\command"; ValueType: string; ValueData: """{app}\Diginsight.SmartDocs.Web.exe"" --desktop ""%1"""
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\.smartdocs-spaces\shell\Diginsight.SmartDocs"; ValueType: string; ValueData: "Open in SmartDocs"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\.smartdocs-spaces\shell\Diginsight.SmartDocs"; ValueName: "Icon"; ValueType: string; ValueData: "{app}\smartdocs.ico"
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\.smartdocs-spaces\shell\Diginsight.SmartDocs\command"; ValueType: string; ValueData: """{app}\Diginsight.SmartDocs.Web.exe"" --desktop ""%1"""

Root: HKCU; Subkey: "Software\Classes\Directory\shell\Diginsight.SmartDocs.Rbac"; ValueType: string; ValueData: "Open in SmartDocs (RBAC enabled)"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\Directory\shell\Diginsight.SmartDocs.Rbac"; ValueName: "Icon"; ValueType: string; ValueData: "{app}\smartdocs.ico"
Root: HKCU; Subkey: "Software\Classes\Directory\shell\Diginsight.SmartDocs.Rbac\command"; ValueType: string; ValueData: """{app}\Diginsight.SmartDocs.Web.exe"" --desktop --rbacenabled true ""%1"""
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\.spaces\shell\Diginsight.SmartDocs.Rbac"; ValueType: string; ValueData: "Open in SmartDocs (RBAC enabled)"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\.spaces\shell\Diginsight.SmartDocs.Rbac"; ValueName: "Icon"; ValueType: string; ValueData: "{app}\smartdocs.ico"
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\.spaces\shell\Diginsight.SmartDocs.Rbac\command"; ValueType: string; ValueData: """{app}\Diginsight.SmartDocs.Web.exe"" --desktop --rbacenabled true ""%1"""
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\.smartdocs-spaces\shell\Diginsight.SmartDocs.Rbac"; ValueType: string; ValueData: "Open in SmartDocs (RBAC enabled)"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\.smartdocs-spaces\shell\Diginsight.SmartDocs.Rbac"; ValueName: "Icon"; ValueType: string; ValueData: "{app}\smartdocs.ico"
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\.smartdocs-spaces\shell\Diginsight.SmartDocs.Rbac\command"; ValueType: string; ValueData: """{app}\Diginsight.SmartDocs.Web.exe"" --desktop --rbacenabled true ""%1"""

[Code]
const
  LegacyKey = 'Software\Classes\.smartdocs-spaces';
  SpacesProgId = 'Diginsight.SmartDocs.Spaces';

var
  PreviousHandler: String;

function LegacyUnassociated: Boolean;
var
  Handler: String;
begin
  Result := (not RegValueExists(HKCR, '.smartdocs-spaces', '')) or
    (RegQueryStringValue(HKCR, '.smartdocs-spaces', '', Handler) and (Handler = ''));
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Handler: String;
begin
  if CurUninstallStep = usUninstall then
  begin
    { Older installers appended an unconditional deletion of this value to the uninstall log. }
    if RegQueryStringValue(HKCU, LegacyKey, '', Handler) then
    begin
      if CompareText(Handler, SpacesProgId) = 0 then
      begin
        if not RegDeleteValue(HKCU, LegacyKey, '') then
          RaiseException('Cannot remove the SmartDocs file association.');
      end
      else
        PreviousHandler := Handler;
    end;
  end
  else if (CurUninstallStep = usPostUninstall) and (PreviousHandler <> '') and
    (not RegValueExists(HKCU, LegacyKey, '')) then
  begin
    if not RegWriteStringValue(HKCU, LegacyKey, '', PreviousHandler) then
      RaiseException('Cannot restore the previous .smartdocs-spaces file association.');
  end;
end;
