@echo off
setlocal
if exist "%~dp0ModernCursorStudio.exe" (
    start "" "%~dp0ModernCursorStudio.exe"
    exit /b 0
)
set "EXE=%~dp0src\ModernCursorStudio\bin\Release\net10.0-windows\ModernCursorStudio.exe"
if not exist "%EXE%" (
    echo Building Modern Cursor Studio...
    dotnet build "%~dp0src\ModernCursorStudio\ModernCursorStudio.csproj" -c Release
)
start "" "%EXE%"
