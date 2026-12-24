@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo The .NET Framework C# compiler was not found.
  echo Install Microsoft .NET Framework 4.8 Developer Pack and try again.
  pause
  exit /b 1
)
"%CSC%" /nologo /target:winexe /out:PocoLauncher.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll launcher\PocoLauncher.cs
if errorlevel 1 (
  echo Build failed.
  pause
  exit /b 1
)
echo Created PocoLauncher.exe
start "" "%~dp0PocoLauncher.exe"
endlocal
