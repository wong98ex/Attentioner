@echo off
setlocal
set ROOT=%~dp0
set EXE=%ROOT%dist\AttentionerLock.exe

if not exist "%EXE%" (
  echo AttentionerLock.exe not found. Building first...
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%ROOT%build-win.ps1"
  if errorlevel 1 (
    echo Build failed.
    exit /b 1
  )
)

start "" "%EXE%"
endlocal
