@echo off
setlocal EnableDelayedExpansion

:: طلب صلاحيات المدير تلقائيا للنسخ داخل ProgramData
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo Requesting Administrator privileges...
    powershell -Command "Start-Process '%~f0' -Verb RunAs"
    exit /b
)

set "PLUGIN_FOLDER=RevitElementIdDockPane.ADSK"
set "INSTALLED=0"

echo ========================================================
echo   Installing Revit Element ID Tool for Navisworks
echo ========================================================
echo.

for %%Y in (2024 2025 2026 2027) do (
    set "SRC_DLL=%~dp0%%Y\RevitElementIdTool.dll"

    for %%P in ("Navisworks Manage" "Navisworks Simulate") do (
        set "NW_PLUGINS=%ProgramData%\Autodesk\%%~P %%Y\Plugins"
        set "DEST_DIR=!NW_PLUGINS!\%PLUGIN_FOLDER%"

        if exist "!NW_PLUGINS!" (
            if exist "!SRC_DLL!" (
                if not exist "!DEST_DIR!" mkdir "!DEST_DIR!"
                copy /Y "!SRC_DLL!" "!DEST_DIR!\RevitElementIdTool.dll" >nul
                if !errorlevel! equ 0 (
                    echo [OK] %%~P %%Y -^> Installed successfully.
                    set /a INSTALLED+=1
                ) else (
                    echo [ERROR] %%~P %%Y -^> Copy failed.
                )
            ) else (
                echo [SKIP] DLL for %%Y not found in package.
            )
        )
    )
)

echo.
if !INSTALLED! equ 0 (
    echo [INFO] No compatible Navisworks 2024-2027 installation found.
) else (
    echo Done! Installed for !INSTALLED! Navisworks product(s).
    echo Open Navisworks ^> Home / View ^> Windows ^> Revit Element ID.
)

echo.
pause
