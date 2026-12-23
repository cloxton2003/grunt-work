@echo off
setlocal
pushd "%~dp0" || exit /b 1

dotnet publish src/GruntWork.Game -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o artifacts/win-x64
if errorlevel 1 (
    popd
    echo Publish failed. Check the errors above and make sure the game is closed.
    if not defined CI pause
    exit /b 1
)

echo Steam shortcut target: "%CD%\artifacts\win-x64\GruntWork.exe"
popd
