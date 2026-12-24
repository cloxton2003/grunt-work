@echo off
setlocal
pushd "%~dp0" || exit /b 1
dotnet build tools/AudioManager -m:1 && dotnet run --project tools/AudioManager --no-build
if errorlevel 1 pause
popd
