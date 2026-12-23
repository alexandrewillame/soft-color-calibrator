@echo off
rem Builds SoftCal and puts everything in the "dist" folder (the version is the one in Directory.Build.props):
rem   dist\Soft Color Calibrator\                    the Windows app, ready to run (run.bat starts it)
rem   dist\SoftColorCalibrator-<version>-win-x64.zip the same, to share
rem   dist\SoftCalCamera-<version>.apk               the Android app, to install on a phone
rem   dist\SoftCalCamera-<version>.aab               the Android app, for Google Play
rem   dist\SHA256SUMS.txt                            checksums of the .zip and the .apk, for the GitHub release
rem
rem   build.bat            both apps
rem   build.bat windows    the Windows app only
rem   build.bat android    the Android app only (what it needs: docs\phone-link.md, "Building the phone app")
rem   build.bat release    the tests first, then both apps
setlocal
cd /d "%~dp0"
set "WHAT=%~1"
if not defined WHAT set "WHAT=all"
set "KNOWN="
for %%w in (all windows android release) do if /i "%WHAT%"=="%%w" set "KNOWN=1"
if not defined KNOWN (
  echo Use: build.bat [windows ^| android ^| release]
  goto :failed
)

set "VERSION="
for /f "usebackq delims=" %%v in (`powershell -NoProfile -Command "([xml](Get-Content -Raw Directory.Build.props)).SelectSingleNode('//Version').InnerText"`) do set "VERSION=%%v"
if not defined VERSION (
  echo The version was not found in Directory.Build.props.
  goto :failed
)
echo SoftCal %VERSION%
if not exist dist mkdir dist

if /i "%WHAT%"=="release" (
  echo.
  echo === Tests
  dotnet test --solution SoftColorCalibrator.slnx
  if errorlevel 1 (
    echo Tests failed: nothing was built.
    goto :failed
  )
)

if /i not "%WHAT%"=="android" (
  call :windows
  if errorlevel 1 goto :failed
)
if /i not "%WHAT%"=="windows" (
  call :android
  if errorlevel 1 goto :failed
)

rem With Unix line endings, so that "sha256sum -c SHA256SUMS.txt" also works on Linux and macOS.
powershell -NoProfile -Command "$ErrorActionPreference = 'Stop'; $lines = @(Get-ChildItem dist -File | Where-Object { $_.Extension -in '.zip', '.apk' } | ForEach-Object { '{0}  {1}' -f (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLower(), $_.Name }); [IO.File]::WriteAllText((Join-Path (Resolve-Path dist) 'SHA256SUMS.txt'), (($lines -join [char]10) + [char]10))"
if errorlevel 1 goto :failed

echo.
echo Done. In the dist folder:
powershell -NoProfile -Command "Get-ChildItem dist -File | ForEach-Object { '  {0:yyyy-MM-dd HH:mm}  {1}' -f $_.LastWriteTime, $_.Name }"
call :wait
exit /b 0

:failed
echo.
echo BUILD FAILED: see the messages above.
call :wait
exit /b 1

rem Started by a double-click, the window stays open so that the result can be read.
:wait
echo %cmdcmdline% | "%SystemRoot%\System32\find.exe" /i "%~nx0" >nul && pause
exit /b 0


:windows
echo.
echo === Windows app
set "APP=Soft Color Calibrator"
rem SoftCal's calibration loader may run from dist and keep its files in use: ask it to stop first. The app starts it
rem again the next time it runs.
powershell -NoProfile -Command "try { [void][System.Threading.EventWaitHandle]::OpenExisting('Local\SoftColorCalibrator.Loader.Stop').Set(); Start-Sleep -Seconds 2 } catch { }"
if exist "dist\%APP%\SoftColorCalibrator.exe" del /q "dist\%APP%\SoftColorCalibrator.exe" 2>nul
if exist "dist\%APP%\SoftColorCalibrator.exe" (
  echo Soft Color Calibrator is running from dist: close it, then build again.
  exit /b 1
)
if exist "dist\%APP%" rmdir /s /q "dist\%APP%"
rem Self-contained: the .NET runtime travels with the app.
dotnet publish src\SoftCal.App\SoftCal.App.csproj -c Release -r win-x64 --self-contained true -o "dist\%APP%" -nologo
if errorlevel 1 exit /b 1
copy /y LICENSE "dist\%APP%\LICENSE.txt" >nul
if exist local\release\windows-readme.txt copy /y local\release\windows-readme.txt "dist\%APP%\README.txt" >nul
del /q dist\SoftColorCalibrator-*-win-x64.zip 2>nul
"%SystemRoot%\System32\tar.exe" -a -cf "dist\SoftColorCalibrator-%VERSION%-win-x64.zip" -C dist "%APP%"
if errorlevel 1 exit /b 1
exit /b 0


:android
echo.
echo === Android app
set "TOOLS=%USERPROFILE%\Android"
set "KEYSTORE=%TOOLS%\softcal-camera.keystore"
set "PASSWORD=%TOOLS%\softcal-camera.password"
set "KEYTOOL=%TOOLS%\openjdk\bin\keytool.exe"
rem Android's thousands of temporary files stay out of this folder: see src\SoftCal.Phone\Directory.Build.props.
set "OUT=%TOOLS%\build\SoftCal.Phone\bin\Release\net10.0-android"

rem The app is signed with its own key, made once and kept with the Android tools (never in this folder), so a new
rem build installs over the old one on the phone. On Google Play it is the upload key: back it up with its password.
if not exist "%KEYSTORE%" (
  if not exist "%KEYTOOL%" (
    echo The JDK was not found in %TOOLS%\openjdk: see docs\phone-link.md.
    exit /b 1
  )
  echo Making the app's signing key in %TOOLS% ...
  rem A random password, on two lines: the signer reads the store's and then the key's from the same file.
  powershell -NoProfile -Command "$ErrorActionPreference = 'Stop'; $b = New-Object byte[] 24; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); $p = [Convert]::ToBase64String($b); [IO.File]::WriteAllText('%PASSWORD%', $p + [Environment]::NewLine + $p + [Environment]::NewLine)"
  if errorlevel 1 (
    echo The signing key's password could not be made.
    exit /b 1
  )
  "%KEYTOOL%" -genkeypair -keystore "%KEYSTORE%" -alias softcal-camera -keyalg RSA -keysize 3072 -validity 20000 -dname "CN=SoftCal Camera" -storepass:file "%PASSWORD%" -keypass:file "%PASSWORD%" -noprompt
  if errorlevel 1 (
    echo The signing key could not be made.
    exit /b 1
  )
)

rem A signing that failed leaves an unsigned app under the signed name, which the next build would keep: start clean.
del /q "%OUT%\com.softcal.app-Signed.apk" "%OUT%\com.softcal.app-Signed.aab" 2>nul
dotnet build src\SoftCal.Phone\SoftCal.Phone.csproj -c Release -nologo
if errorlevel 1 exit /b 1
del /q dist\SoftCalCamera-*.apk dist\SoftCalCamera-*.aab 2>nul
copy /y "%OUT%\com.softcal.app-Signed.apk" "dist\SoftCalCamera-%VERSION%.apk" >nul
if errorlevel 1 exit /b 1
copy /y "%OUT%\com.softcal.app-Signed.aab" "dist\SoftCalCamera-%VERSION%.aab" >nul
if errorlevel 1 exit /b 1
exit /b 0
