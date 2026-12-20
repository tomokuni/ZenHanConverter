@echo off
setlocal
chcp 65001 >nul

rem ============================================================
rem  ZenHanConverter (all UI) publish script
rem
rem  ASCII only.  The UI-specific scripts own publish behavior and output paths.
rem  This script deletes all existing intermediate files (bin / obj) first, then
rem  executes those scripts in sequence and stops at the first failure.
rem
rem  Usage:
rem    call publish_All.bat [rid]
rem  Default RID: win-x64
rem ============================================================

echo [INFO] Deleting all intermediate files (bin / obj)
pwsh -NoProfile -File "%~dp0clean_intermediates.ps1"
if errorlevel 1 (
    echo [ERROR] Failed to delete intermediate files.
    exit /b 1
)

set "RID=%~1"
if not defined RID set "RID=win-x64"

echo [INFO] Publishing all UI: AvaloniaUI
call "%~dp0publish_AvaloniaUI.bat" "%RID%"
if errorlevel 1 (
    echo [ERROR] AvaloniaUI publish failed.
    exit /b 1
)

echo [INFO] Publishing all UI: MewUI
call "%~dp0publish_MewUI.bat" "%RID%"
if errorlevel 1 (
    echo [ERROR] MewUI publish failed.
    exit /b 1
)

echo [INFO] Publishing all UI: WinForms
call "%~dp0publish_WinForms.bat" "%RID%"
if errorlevel 1 (
    echo [ERROR] WinForms publish failed.
    exit /b 1
)

echo [INFO] Publishing all UI: WinUI3
call "%~dp0publish_WinUI3.bat" "%RID%"
if errorlevel 1 (
    echo [ERROR] WinUI3 publish failed.
    exit /b 1
)

echo [OK] All UI publish completed.
exit /b 0
