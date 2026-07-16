@echo off
setlocal EnableExtensions
REM Hermes Anywhere portable compatibility launcher.
REM All writable locations are resolved from this file or an explicit paths file.

set "ROOT=%~dp0"
if "%ROOT:~-1%"=="\" set "ROOT=%ROOT:~0,-1%"

set "HERMES_EXE=%ROOT%\Hermes\Hermes.exe"
set "WORKSPACE=%ROOT%\workspace"
set "CACHE_ROOT=%WORKSPACE%\cache"
if exist "%ROOT%\hermes-anywhere.paths.cmd" call "%ROOT%\hermes-anywhere.paths.cmd"
if defined HERMES_ANYWHERE_DATA_ROOT set "WORKSPACE=%HERMES_ANYWHERE_DATA_ROOT%"
if defined HERMES_ANYWHERE_CACHE_ROOT set "CACHE_ROOT=%HERMES_ANYWHERE_CACHE_ROOT%"

set "USER_DATA=%WORKSPACE%\userData"
set "HERMES_HOME=%WORKSPACE%\hermes-home"
set "LOG_DIR=%WORKSPACE%\logs"
set "VENV_PY=%HERMES_HOME%\hermes-agent\venv\Scripts\python.exe"
set "VENV_SCRIPTS=%HERMES_HOME%\hermes-agent\venv\Scripts"
set "REPAIR_SCRIPT=%ROOT%\Repair-Portable-Venv.ps1"
set "WEB_DIST_SCRIPT=%ROOT%\Extract-Hermes-WebDist.ps1"

if not exist "%USER_DATA%" mkdir "%USER_DATA%">nul
if not exist "%HERMES_HOME%" mkdir "%HERMES_HOME%">nul
if not exist "%LOG_DIR%" mkdir "%LOG_DIR%">nul

set "CLEAN_PATH="
for %%P in ("%PATH:;=" "%") do (
    set "P=%%~P"
    set "SKIP="
    call :PATH_FILTER
)
goto :PATH_DONE

:PATH_FILTER
echo(%P% | findstr /I /C:"Python3" /C:"WindowsApps" /C:"uv\python" /C:"\.local\bin" >nul && set "SKIP=1"
if not defined SKIP set "CLEAN_PATH=%CLEAN_PATH%;%P%"
goto :eof

:PATH_DONE
if not exist "%REPAIR_SCRIPT%" (
    echo [ERROR] Portable venv repair script not found: %REPAIR_SCRIPT%
    pause
    exit /b 1
)
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%REPAIR_SCRIPT%" -BundleRoot "%ROOT%"
if errorlevel 1 (
    echo [ERROR] Portable Python environment repair failed. See %LOG_DIR%\portable-repair.log
    pause
    exit /b 1
)

set "PATH=%ROOT%\portable-bin;%VENV_SCRIPTS%;%ROOT%\runtime\python;%ROOT%\runtime\uv;%ROOT%\runtime\git\cmd;%ROOT%\Hermes;%CLEAN_PATH%"
set "HERMES_DESKTOP_USER_DATA_DIR=%USER_DATA%"
set "HERMES_HOME=%HERMES_HOME%"
set "HERMES_DESKTOP_PYTHON=%VENV_PY%"
set "UV_CACHE_DIR=%CACHE_ROOT%\uv"
REM Electron outlives this console; forcing logging would leave invalid pipe handles.
set "ELECTRON_ENABLE_LOGGING="
set "ELECTRON_DISABLE_SECURITY_WARNINGS=1"

if not exist "%WEB_DIST_SCRIPT%" (
    echo [ERROR] Hermes web UI extraction script not found: %WEB_DIST_SCRIPT%
    pause
    exit /b 1
)
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%WEB_DIST_SCRIPT%" -BundleRoot "%ROOT%"
if errorlevel 1 (
    echo [ERROR] Hermes packaged web UI could not be prepared.
    pause
    exit /b 1
)
set "HERMES_DESKTOP_WEB_DIST=%ROOT%\Hermes\resources\web-dist"

if not exist "%HERMES_EXE%" (
    echo [ERROR] Hermes.exe not found: %HERMES_EXE%
    pause
    exit /b 1
)

REM Detach Electron from this short-lived console to prevent EPIPE failures.
powershell.exe -NoLogo -NoProfile -WindowStyle Hidden -Command "Start-Process -FilePath $env:HERMES_EXE -WorkingDirectory $env:ROOT"
if errorlevel 1 (
    echo [ERROR] Hermes could not be started.
    pause
    exit /b 1
)

endlocal
