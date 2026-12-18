@echo off
cd /d "%~dp0"
set "V=%~1"
if not defined V set "V=1.0.1"
dotnet publish Brisa.csproj -c Release -p:Version=%V% -o bin\app || exit /b 1
copy /y bin\app\Brisa.exe . >nul || exit /b 1
dotnet publish Brisa.csproj -c Release -p:Version=%V% -p:Smoke=true -o bin\smoke || exit /b 1
copy /y bin\smoke\Tests.exe . >nul || exit /b 1
Tests.exe || exit /b 1
