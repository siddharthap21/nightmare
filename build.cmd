@echo off
rem Builds Nightmare.exe with the compiler included in Windows. No Visual Studio needed.
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe" "%~dp0Nightmare.csproj" /nologo /v:minimal /p:Configuration=Release
if errorlevel 1 exit /b 1
echo.
echo Built "%~dp0bin\Release\Nightmare.exe"
