@echo off
REM Builds APK\AR_NISHON_OVCHISI.apk from the command line.
REM Usage: build_apk.bat "C:\Program Files\Unity\Hub\Editor\2022.3.62f1\Editor\Unity.exe"
set UNITY=%~1
if "%UNITY%"=="" set UNITY=C:\Program Files\Unity\Hub\Editor\2022.3.62f1\Editor\Unity.exe
"%UNITY%" -batchmode -quit -projectPath "%~dp0." -buildTarget Android -executeMethod ARTargetHunter.EditorTools.ProjectSetup.BuildFromCommandLine -apkPath "%~dp0..\APK\AR_NISHON_OVCHISI.apk" -logFile "%~dp0build.log"
if %ERRORLEVEL% NEQ 0 (echo Build FAILED - see build.log & exit /b 1)
echo Done: %~dp0..\APK\AR_NISHON_OVCHISI.apk
