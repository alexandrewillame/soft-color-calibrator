@echo off
rem Starts the last build of Soft Color Calibrator (made by build.bat).
setlocal
cd /d "%~dp0"
set "APP=dist\Soft Color Calibrator\SoftColorCalibrator.exe"
if not exist "%APP%" (
  echo The app is not built yet: run build.bat first.
  pause
  exit /b 1
)
start "" "%APP%"
