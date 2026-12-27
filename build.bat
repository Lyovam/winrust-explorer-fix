@echo off
rem Builds FileExplorerFix.exe with the C# compiler that is part of Windows (.NET Framework 4.x).
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo csc.exe not found. Install .NET Framework 4.x.
  exit /b 1
)
"%CSC%" /nologo /target:winexe /out:"%~dp0FileExplorerFix.exe" "%~dp0FileExplorerFix.cs"
if errorlevel 1 exit /b 1
echo Built: %~dp0FileExplorerFix.exe
