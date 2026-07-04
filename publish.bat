@echo off
setlocal

echo Publishing RtspViewer (self-contained, win-x64)...
dotnet publish -c Release -r win-x64 --self-contained true

if %errorlevel% neq 0 (
    echo.
    echo Publish failed.
    pause
    exit /b %errorlevel%
)

set PUBLISH_DIR=bin\Release\net9.0-windows\win-x64\publish
set OUTPUT_ZIP=RtspViewer-win-x64.zip

echo.
echo Creating %OUTPUT_ZIP%...
if exist %OUTPUT_ZIP% del %OUTPUT_ZIP%
powershell -NoProfile -Command "Compress-Archive -Path '%PUBLISH_DIR%\*' -DestinationPath '%OUTPUT_ZIP%' -Force"

if %errorlevel% neq 0 (
    echo.
    echo Zip creation failed.
    pause
    exit /b %errorlevel%
)

echo.
echo Done. Distribution package: %OUTPUT_ZIP%
pause
