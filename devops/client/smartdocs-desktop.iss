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

[Registry]
Root: HKCU; Subkey: "Software\Classes\Directory\shell\Diginsight.SmartDocs"; ValueType: string; ValueData: "Open in SmartDocs"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\Directory\shell\Diginsight.SmartDocs\command"; ValueType: string; ValueData: """{app}\Diginsight.SmartDocs.Web.exe"" --desktop ""%1"""
Root: HKCU; Subkey: "Software\Classes\.smartdocs-spaces"; ValueType: string; ValueData: "Diginsight.SmartDocs.Spaces"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Diginsight.SmartDocs.Spaces"; ValueType: string; ValueData: "SmartDocs Spaces"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\Diginsight.SmartDocs.Spaces\shell\open"; ValueType: string; ValueData: "Open in SmartDocs"
Root: HKCU; Subkey: "Software\Classes\Diginsight.SmartDocs.Spaces\shell\open\command"; ValueType: string; ValueData: """{app}\Diginsight.SmartDocs.Web.exe"" --desktop ""%1"""
