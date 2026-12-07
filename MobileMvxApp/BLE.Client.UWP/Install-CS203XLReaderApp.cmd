@echo off
REM Installs the CS203XL RFID Reader UWP app on this PC.
REM
REM The .msixbundle is not dependency-complete on a PC without Visual Studio:
REM it declares PackageDependency on framework packages that Visual Studio
REM pre-installs (Microsoft.NET.Native.*, Microsoft.NET.Core*, Microsoft.VCLibs.*).
REM This wrapper installs those Microsoft-signed packages first, then the bundle.
REM
REM A .cmd wrapper is used because the default PowerShell execution policy on
REM many machines blocks running .ps1 files directly.

setlocal
set "SCRIPT=%~dp0Install-CS203XLReaderApp.ps1"

if not exist "%SCRIPT%" (
    echo ERROR: Install-CS203XLReaderApp.ps1 not found next to this script.
    exit /b 1
)

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%SCRIPT%" %*
set "RC=%ERRORLEVEL%"

echo.
if %RC% NEQ 0 (
    echo Installation failed with exit code %RC%.
    echo If the message mentions package dependencies, run this .cmd as Administrator.
) else (
    echo Installation finished.
)
exit /b %RC%
