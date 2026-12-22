@echo off
REM ---------------------------------------------------------------------------
REM Create the setup file of grepWinUi (Release, 64 bit, .NET included)
REM
REM Usage:  create_install.bat
REM Needs:  .NET SDK 10 or newer, Inno Setup 7 or 6.3+ (only on this PC, not where grepWinUi is installed):
REM         winget install --id JRSoftware.InnoSetup.7 -e
REM Script: installer\grepWinUi.iss, version number from GrepWinUi.App.csproj
REM Output: artifacts\installer\grepWinUi-<version>-setup.exe
REM ---------------------------------------------------------------------------
setlocal

for %%i in ("%~dp0..") do set "ROOT=%%~fi"
set "PUBLISH=%ROOT%\artifacts\publish"

where dotnet >nul 2>nul
if errorlevel 1 (
    echo ERROR: dotnet not found. Install the free .NET SDK 10 or newer: https://dotnet.microsoft.com/download
    exit /b 1
)

REM --- Find the Inno Setup compiler (installed for this user or for all users) ---
set "ISCC="
for %%d in (
    "%LocalAppData%\Programs\Inno Setup 7"
    "%ProgramFiles%\Inno Setup 7"
    "%ProgramFiles(x86)%\Inno Setup 7"
    "%LocalAppData%\Programs\Inno Setup 6"
    "%ProgramFiles%\Inno Setup 6"
    "%ProgramFiles(x86)%\Inno Setup 6"
) do if not defined ISCC if exist "%%~d\ISCC.exe" set "ISCC=%%~d\ISCC.exe"
if not defined ISCC (
    echo ERROR: Inno Setup not found. Install it with: winget install --id JRSoftware.InnoSetup.7 -e
    exit /b 1
)
echo Inno Setup: %ISCC%

REM --- Publish into an empty folder, so no old files get into the setup ---
if exist "%PUBLISH%" rmdir /s /q "%PUBLISH%"
if exist "%PUBLISH%" (
    echo ERROR: Cannot empty %PUBLISH%. Is a program started from there?
    exit /b 1
)
dotnet publish "%ROOT%\src\GrepWinUi.App\GrepWinUi.App.csproj" -nologo -c Release -r win-x64 --self-contained true -p:DebugType=none -o "%PUBLISH%"
if errorlevel 1 (
    echo PUBLISH FAILED
    exit /b 1
)

"%ISCC%" /Qp "%ROOT%\installer\grepWinUi.iss"
if errorlevel 1 (
    echo SETUP FAILED
    exit /b 1
)

echo.
echo SETUP OK: %ROOT%\artifacts\installer\
endlocal & exit /b 0
