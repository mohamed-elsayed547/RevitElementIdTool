#define MyAppName "Revit Element ID Tool"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "ADSK / BIM Tools"
#define MyPluginFolder "RevitElementIdTool"
#define StageDir "..\package_stage"

[Setup]
AppId={{9B6E7D4A-3C21-4F8E-A512-7D8E9F0A1B2C}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyPluginFolder}
DisableDirPage=yes
DisableProgramGroupPage=yes
Architectures=x64compatible
Compression=lzma2
SolidCompression=yes
PrivilegesRequired=admin
OutputDir=..\setup_output
OutputBaseFilename=RevitElementIdTool-Setup-{#MyAppVersion}
Uninstallable=yes
UninstallDisplayName={#MyAppName} ({#MyAppVersion})

[Files]
Source: "{#StageDir}\2024\{#MyPluginFolder}.dll"; DestDir: "{commonappdata}\Autodesk\Navisworks Manage 2024\Plugins\{#MyPluginFolder}"; Flags: ignoreversion; Check: DirExists('{commonappdata}\Autodesk\Navisworks Manage 2024')
Source: "{#StageDir}\2024\{#MyPluginFolder}.dll"; DestDir: "{commonappdata}\Autodesk\Navisworks Simulate 2024\Plugins\{#MyPluginFolder}"; Flags: ignoreversion; Check: DirExists('{commonappdata}\Autodesk\Navisworks Simulate 2024')

Source: "{#StageDir}\2025\{#MyPluginFolder}.dll"; DestDir: "{commonappdata}\Autodesk\Navisworks Manage 2025\Plugins\{#MyPluginFolder}"; Flags: ignoreversion; Check: DirExists('{commonappdata}\Autodesk\Navisworks Manage 2025')
Source: "{#StageDir}\2025\{#MyPluginFolder}.dll"; DestDir: "{commonappdata}\Autodesk\Navisworks Simulate 2025\Plugins\{#MyPluginFolder}"; Flags: ignoreversion; Check: DirExists('{commonappdata}\Autodesk\Navisworks Simulate 2025')

Source: "{#StageDir}\2026\{#MyPluginFolder}.dll"; DestDir: "{commonappdata}\Autodesk\Navisworks Manage 2026\Plugins\{#MyPluginFolder}"; Flags: ignoreversion; Check: DirExists('{commonappdata}\Autodesk\Navisworks Manage 2026')
Source: "{#StageDir}\2026\{#MyPluginFolder}.dll"; DestDir: "{commonappdata}\Autodesk\Navisworks Simulate 2026\Plugins\{#MyPluginFolder}"; Flags: ignoreversion; Check: DirExists('{commonappdata}\Autodesk\Navisworks Simulate 2026')

Source: "{#StageDir}\2027\{#MyPluginFolder}.dll"; DestDir: "{commonappdata}\Autodesk\Navisworks Manage 2027\Plugins\{#MyPluginFolder}"; Flags: ignoreversion; Check: DirExists('{commonappdata}\Autodesk\Navisworks Manage 2027')
Source: "{#StageDir}\2027\{#MyPluginFolder}.dll"; DestDir: "{commonappdata}\Autodesk\Navisworks Simulate 2027\Plugins\{#MyPluginFolder}"; Flags: ignoreversion; Check: DirExists('{commonappdata}\Autodesk\Navisworks Simulate 2027')
