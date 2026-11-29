@echo off
setlocal EnableDelayedExpansion

cd /d "%~dp0"

set "CSPROJ=RevitElementIdTool.csproj"
if not exist "%CSPROJ%" (
    echo [ERROR] Cannot find %CSPROJ% in: %CD%
    pause
    exit /b 1
)

set "STAGE=package_stage"
if exist "%STAGE%" rmdir /s /q "%STAGE%"
mkdir "%STAGE%"

set "BUILT_COUNT=0"

for %%Y in (2024 2025 2026 2027) do (
    set "HAS_NW=0"
    if exist "C:\Program Files\Autodesk\Navisworks Manage %%Y\Autodesk.Navisworks.Api.dll" set "HAS_NW=1"
    if exist "C:\Program Files\Autodesk\Navisworks Simulate %%Y\Autodesk.Navisworks.Api.dll" set "HAS_NW=1"

    if "!HAS_NW!"=="1" (
        echo Building for Navisworks %%Y...
        dotnet build "%CSPROJ%" -c Release -p:NavisworksVersion=%%Y
        if !errorlevel! equ 0 (
            if exist "bin\%%Y\Release\RevitElementIdTool.dll" (
                mkdir "%STAGE%\%%Y"
                copy /Y "bin\%%Y\Release\RevitElementIdTool.dll" "%STAGE%\%%Y\" >nul
                set /a BUILT_COUNT+=1
            )
        )
    )
)

if %BUILT_COUNT% equ 0 (
    echo [ERROR] No Navisworks 2024-2027 SDK DLLs were found or build failed.
    pause
    exit /b 1
)

if exist "installer\install.bat" (
    copy /Y "installer\install.bat" "%STAGE%\" >nul
)

set "ISCC=C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
if exist "%ISCC%" (
    echo Building Windows Installer EXE...
    "%ISCC%" "installer\RevitElementIdTool.iss"
) else (
    echo [INFO] Inno Setup 6 not found. Skipping .exe installer generation.
)

powershell -Command "Compress-Archive -Path '%STAGE%\*' -DestinationPath 'RevitElementIdTool-AllVersions.zip' -Force"

echo.
echo Done! Package created: RevitElementIdTool-AllVersions.zip
if exist "setup_output\RevitElementIdTool-Setup-1.0.0.exe" (
    echo Windows Installer created: setup_output\RevitElementIdTool-Setup-1.0.0.exe
)
pause
