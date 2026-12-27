@echo off
setlocal
pushd "%~dp0" || exit /b 1
dotnet run -c Release --project src/GruntWork.Game -- --preview-cheats
if errorlevel 1 pause
popd
