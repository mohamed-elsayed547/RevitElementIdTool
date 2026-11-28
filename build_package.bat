@echo off
setlocal EnableDelayedExpansion

set "STAGE=package_stage"
if exist "%STAGE%" rmdir /s /q "%STAGE%"
mkdir "%STAGE%"

for %%Y in (2024 2025 2026 2027) do (
    if exist "C:\Program Files\Autodesk\Navisworks Manage %%Y\Autodesk.Navisworks.Api.dll" (
        echo Building for Navisworks %%Y...
        dotnet build RevitElementIdTool.csproj -c Release -p:NavisworksVersion=%%Y
        if !errorlevel! equ 0 (
            mkdir "%STAGE%\%%Y"
            copy /Y "bin\%%Y\Release\RevitElementIdTool.dll" "%STAGE%\%%Y\" >nul
        )
    )
)

copy /Y "installer\install.bat" "%STAGE%\" >nul
powershell -Command "Compress-Archive -Path '%STAGE%\*' -DestinationPath 'RevitElementIdTool-AllVersions.zip' -Force"

echo.
echo Done! Package created: RevitElementIdTool-AllVersions.zip
pause
