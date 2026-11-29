@echo off
setlocal EnableDelayedExpansion

:: Check for Administrator privileges
net session >nul 2>&1
if %errorLevel% neq 0 (
    echo Requesting Administrator privileges...
    powershell -Command "Start-Process '%~f0' -Verb RunAs"
    exit /b
)

set "SCRIPT_DIR=%~dp0"
set "PLUGIN_NAME=RevitElementIdTool"
set "INSTALLED_COUNT=0"

echo ======================================================
echo   Installing Revit Element ID Tool (2024 - 2027)
echo ======================================================
echo.

for %%Y in (2024 2025 2026 2027) do (
    if exist "%SCRIPT_DIR%%%Y\%PLUGIN_NAME%.dll" (
        for %%P in ("Navisworks Manage %%Y" "Navisworks Simulate %%Y") do (
            set "APP_DIR=C:\Program Files\Autodesk\%%~P"
            if exist "!APP_DIR!" (
                set "TARGET_DIR=%ProgramData%\Autodesk\%%~P\Plugins\%PLUGIN_NAME%"
                if not exist "!TARGET_DIR!" mkdir "!TARGET_DIR!"
                copy /Y "%SCRIPT_DIR%%%Y\%PLUGIN_NAME%.dll" "!TARGET_DIR!\" >nul
                if !errorlevel! equ 0 (
                    echo [OK] Installed for %%~P
                    set /a INSTALLED_COUNT+=1
                ) else (
                    echo [ERROR] Failed to copy to !TARGET_DIR!
                )
            )
        )
    )
)

echo.
if %INSTALLED_COUNT% equ 0 (
    echo No matching Autodesk Navisworks 2024-2027 installations were found.
) else (
    echo Installation complete! Installed for %INSTALLED_COUNT% Navisworks product(s).
    echo Restart Navisworks and open "Revit Element ID" from the Tool Add-ins tab.
)

echo.
pause
